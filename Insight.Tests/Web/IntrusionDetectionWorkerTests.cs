using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Models.Enums;
using Insight.Web.Core.Observability;
using Insight.Web.Core.Observability.Interfaces;
using Insight.Web.Core.Observability.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

/// <summary>
/// 入侵检测后台服务测试。
/// </summary>
[TestFixture]
public class IntrusionDetectionWorkerTests
{
    /// <summary>
    /// 测试请求爆发时会触发入侵检测保护信号。
    /// </summary>
    [Test]
    public async Task Should_ReportProtectionSignal_When_RequestBurstDetected()
    {
        Mock<IRequestObservationStore> requestObservationStore = new();
        DateTime now = DateTime.UtcNow;
        RequestObservation[] observations = Enumerable.Range(0, 6)
            .Select(index => new RequestObservation("10.0.0.8", "/api/users", "GET", 200, "browser", now.AddSeconds(-index)))
            .ToArray();
        requestObservationStore.Setup(item => item.GetSince(It.IsAny<DateTime>())).Returns(observations);
        Mock<ISystemProtectionSignalSink> signalSink = new();
        signalSink
            .Setup(item => item.ReportAsync(It.IsAny<SystemProtectionSignal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionCoordinationDecision(false, false, SystemProtectionMode.ReadOnlyDegraded, "intrusion", 1, 1));
        IntrusionDetectionWorker worker = CreateWorker(requestObservationStore.Object, signalSink.Object, new IntrusionDetectionOptions
        {
            Enabled = true,
            RequestsPerIpThreshold = 5
        });

        await worker.ExecuteOnceAsync(CancellationToken.None);

        signalSink.Verify(
            item => item.ReportAsync(
                It.Is<SystemProtectionSignal>(signal => signal.Source == "intrusion-detection" && signal.Name == "abnormal_request_burst"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// 测试敏感接口探测时会触发入侵检测保护信号。
    /// </summary>
    [Test]
    public async Task Should_ReportProtectionSignal_When_SensitiveEndpointProbeDetected()
    {
        Mock<IRequestObservationStore> requestObservationStore = new();
        DateTime now = DateTime.UtcNow;
        RequestObservation[] observations =
        [
            new("172.16.0.9", "/api/system/recover", "POST", 404, "scanner", now),
            new("172.16.0.9", "/api/system/emergency-lock", "POST", 401, "scanner", now.AddSeconds(-1)),
            new("172.16.0.9", "/api/auth/password/reset", "POST", 403, "scanner", now.AddSeconds(-2))
        ];
        requestObservationStore.Setup(item => item.GetSince(It.IsAny<DateTime>())).Returns(observations);
        Mock<ISystemProtectionSignalSink> signalSink = new();
        signalSink
            .Setup(item => item.ReportAsync(It.IsAny<SystemProtectionSignal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionCoordinationDecision(false, false, SystemProtectionMode.EmergencyLocked, "intrusion", 1, 1));
        IntrusionDetectionWorker worker = CreateWorker(requestObservationStore.Object, signalSink.Object, new IntrusionDetectionOptions
        {
            Enabled = true,
            SensitiveEndpointProbeThreshold = 3,
            DistinctSensitivePathThreshold = 3
        });

        await worker.ExecuteOnceAsync(CancellationToken.None);

        signalSink.Verify(
            item => item.ReportAsync(
                It.Is<SystemProtectionSignal>(signal => signal.Source == "intrusion-detection" && signal.Name == "sensitive_endpoint_probe"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// 测试可信来源 IP 不会触发入侵检测保护信号。
    /// </summary>
    [Test]
    public async Task Should_NotReportProtectionSignal_When_ClientIpTrusted()
    {
        Mock<IRequestObservationStore> requestObservationStore = new();
        DateTime now = DateTime.UtcNow;
        RequestObservation[] observations = Enumerable.Range(0, 6)
            .Select(index => new RequestObservation("10.0.0.8", "/api/system/recover", "POST", 404, "scanner", now.AddSeconds(-index)))
            .ToArray();
        requestObservationStore.Setup(item => item.GetSince(It.IsAny<DateTime>())).Returns(observations);
        Mock<ISystemProtectionSignalSink> signalSink = new();
        Mock<IIntrusionDetectionPolicyStore> policyStore = new();
        policyStore.Setup(item => item.GetCurrent()).Returns(new IntrusionDetectionPolicySnapshot(new[] { "10.0.0.8" }, Array.Empty<string>(), Array.Empty<string>(), DateTime.UtcNow, "admin"));
        Mock<ILogger<IntrusionDetectionWorker>> logger = new();
        IntrusionDetectionWorker worker = new(Options.Create(new IntrusionDetectionOptions
        {
            Enabled = true,
            RequestsPerIpThreshold = 5,
            LookbackSeconds = 300
        }), requestObservationStore.Object, logger.Object, new InMemorySystemSecurityDetectionStore(), policyStore.Object, null, signalSink.Object);

        await worker.ExecuteOnceAsync(CancellationToken.None);

        signalSink.Verify(item => item.ReportAsync(It.IsAny<SystemProtectionSignal>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// 创建入侵检测后台服务。
    /// </summary>
    /// <param name="requestObservationStore">请求观测存储接口。</param>
    /// <param name="signalSink">系统保护信号接收接口。</param>
    /// <param name="options">入侵检测配置选项。</param>
    /// <returns>入侵检测后台服务。</returns>
    private static IntrusionDetectionWorker CreateWorker(IRequestObservationStore requestObservationStore, ISystemProtectionSignalSink signalSink, IntrusionDetectionOptions options)
    {
        options.LookbackSeconds = 300;
        Mock<ILogger<IntrusionDetectionWorker>> logger = new();
        Mock<IIntrusionDetectionPolicyStore> policyStore = new();
        policyStore.Setup(item => item.GetCurrent()).Returns(new IntrusionDetectionPolicySnapshot(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), DateTime.UtcNow, "test"));
        return new IntrusionDetectionWorker(Options.Create(options), requestObservationStore, logger.Object, new InMemorySystemSecurityDetectionStore(), policyStore.Object, null, signalSink);
    }
}
