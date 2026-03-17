using FluentAssertions;
using Insight.Application.Core.Models;
using Insight.Infrastructure.Core.Resilience.Options;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Models.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 系统保护信号协调器测试。
/// </summary>
[TestFixture]
public class SystemProtectionSignalCoordinatorTests
{
    /// <summary>
    /// 测试达到阈值后会给出保护模式建议，但默认不自动应用。
    /// </summary>
    [Test]
    public async Task Should_RecommendModeWithoutApplying_When_AutoApplyDisabled()
    {
        var stateStore = new Mock<ISystemProtectionStateStore>();
        stateStore.Setup(x => x.GetCurrent())
            .Returns(new SystemProtectionStateSnapshot(SystemProtectionMode.Normal, "normal", DateTime.UtcNow));
        var options = Options.Create(new SystemProtectionAutomationOptions
        {
            Enabled = true,
            AutoApplyModeChanges = false,
            SignalWindowSeconds = 300,
            DefaultThreshold = 3
        });
        var logger = new Mock<ILogger<SystemProtectionSignalCoordinator>>();
        var coordinator = new SystemProtectionSignalCoordinator(stateStore.Object, options, logger.Object);

        await coordinator.ReportAsync(new SystemProtectionSignal("operational-alerting", "readiness_unhealthy_rate", "service unhealthy", SystemProtectionMode.ReadOnlyDegraded, 3, DateTime.UtcNow));
        await coordinator.ReportAsync(new SystemProtectionSignal("operational-alerting", "readiness_unhealthy_rate", "service unhealthy", SystemProtectionMode.ReadOnlyDegraded, 3, DateTime.UtcNow));
        SystemProtectionCoordinationDecision decision = await coordinator.ReportAsync(new SystemProtectionSignal("operational-alerting", "readiness_unhealthy_rate", "service unhealthy", SystemProtectionMode.ReadOnlyDegraded, 3, DateTime.UtcNow));

        decision.ShouldRecommend.Should().BeTrue();
        decision.ShouldApply.Should().BeFalse();
        decision.Mode.Should().Be(SystemProtectionMode.ReadOnlyDegraded);
        stateStore.Verify(x => x.SetMode(It.IsAny<SystemProtectionMode>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<string?>()), Times.Never);
    }

    /// <summary>
    /// 测试启用自动应用后会写入新的保护模式。
    /// </summary>
    [Test]
    public async Task Should_ApplyMode_When_AutoApplyEnabled()
    {
        var stateStore = new Mock<ISystemProtectionStateStore>();
        stateStore.Setup(x => x.GetCurrent())
            .Returns(new SystemProtectionStateSnapshot(SystemProtectionMode.Normal, "normal", DateTime.UtcNow));
        var options = Options.Create(new SystemProtectionAutomationOptions
        {
            Enabled = true,
            AutoApplyModeChanges = true,
            SignalWindowSeconds = 300,
            DefaultThreshold = 1
        });
        var logger = new Mock<ILogger<SystemProtectionSignalCoordinator>>();
        var coordinator = new SystemProtectionSignalCoordinator(stateStore.Object, options, logger.Object);

        SystemProtectionCoordinationDecision decision = await coordinator.ReportAsync(
            new SystemProtectionSignal("operational-alerting", "readiness_unhealthy_rate", "unhealthy", SystemProtectionMode.ReadOnlyDegraded, 1, DateTime.UtcNow));

        decision.ShouldRecommend.Should().BeTrue();
        decision.ShouldApply.Should().BeTrue();
        stateStore.Verify(
            x => x.SetMode(
                SystemProtectionMode.ReadOnlyDegraded,
                It.Is<string>(value => value.Contains("auto-protection", StringComparison.Ordinal)),
                It.IsAny<DateTime>(),
                "system-protection-coordinator"),
            Times.Once);
    }

    /// <summary>
    /// 测试登录信号即使达到阈值也不会触发系统保护模式变更。
    /// </summary>
    [Test]
    public async Task Should_NotRecommendMode_When_SignalSourceIsLogin()
    {
        var stateStore = new Mock<ISystemProtectionStateStore>();
        stateStore.Setup(x => x.GetCurrent())
            .Returns(new SystemProtectionStateSnapshot(SystemProtectionMode.Normal, "normal", DateTime.UtcNow));
        var options = Options.Create(new SystemProtectionAutomationOptions
        {
            Enabled = true,
            AutoApplyModeChanges = true,
            SignalWindowSeconds = 300,
            DefaultThreshold = 1
        });
        var logger = new Mock<ILogger<SystemProtectionSignalCoordinator>>();
        var coordinator = new SystemProtectionSignalCoordinator(stateStore.Object, options, logger.Object);

        SystemProtectionCoordinationDecision decision = await coordinator.ReportAsync(
            new SystemProtectionSignal("login", "anomalous_login", "login challenge required", SystemProtectionMode.ReadOnlyDegraded, 1, DateTime.UtcNow));

        decision.ShouldRecommend.Should().BeFalse();
        decision.ShouldApply.Should().BeFalse();
        decision.Reason.Should().Contain("not eligible");
        stateStore.Verify(
            x => x.SetMode(It.IsAny<SystemProtectionMode>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<string?>()),
            Times.Never);
    }
}
