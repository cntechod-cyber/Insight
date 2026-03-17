using System.Text.Json;
using FluentAssertions;
using Insight.Application.Modules.AuditOutbox.Interfaces;
using Insight.Application.Modules.SystemManagement.Commands;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Infrastructure.Modules.SystemManagement.Handlers;
using Insight.Shared.Time.Implementations;
using Insight.Shared.UnitOfWork.Interfaces;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 更新入侵检测策略命令处理器测试。
/// </summary>
[TestFixture]
public class UpdateIntrusionDetectionPolicyCommandHandlerTests
{
    /// <summary>
    /// 测试保存策略时会写入安全审计 Outbox。
    /// </summary>
    [Test]
    public async Task Should_WriteSecurityAuditOutbox_When_IntrusionPolicyUpdated()
    {
        Mock<IIntrusionDetectionPolicyStore> policyStore = new();
        policyStore.Setup(item => item.GetCurrent())
            .Returns(new IntrusionDetectionPolicySnapshot(
                new[] { "10.0.0.1" },
                Array.Empty<string>(),
                Array.Empty<string>(),
                new DateTime(2026, 3, 16, 0, 0, 0, DateTimeKind.Utc),
                "seed"));
        Mock<IAuditOutboxWriter> auditOutboxWriter = new();
        Mock<IUnitOfWork> unitOfWork = new();
        FrozenTimeProvider timeProvider = new();
        timeProvider.Freeze(new DateTime(2026, 3, 17, 5, 6, 7, DateTimeKind.Utc));
        UpdateIntrusionDetectionPolicyCommandHandler handler = new(policyStore.Object, auditOutboxWriter.Object, unitOfWork.Object, timeProvider);

        var result = await handler.HandleAsync(new UpdateIntrusionDetectionPolicyCommand
        {
            TrustedClientIps = new[] { "10.0.0.1", "10.0.0.2" },
            InternalScannerTokens = new[] { "internal-scanner" },
            AllowedProbePaths = new[] { "/healthz" },
            UpdatedBy = "security-admin"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        policyStore.Verify(item => item.Save(It.Is<IntrusionDetectionPolicySnapshot>(snapshot =>
            snapshot.UpdatedBy == "security-admin" &&
            snapshot.TrustedClientIps.Contains("10.0.0.2"))), Times.Once);
        auditOutboxWriter.Verify(item => item.WriteAsync(
            "IntrusionDetectionPolicy.Updated",
            It.Is<string>(payload => HasIntrusionAuditPayload(payload)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// 判断入侵检测策略审计负载是否包含关键字段。
    /// </summary>
    /// <param name="payload">审计负载。</param>
    /// <returns>如果负载有效则返回 true。</returns>
    private static bool HasIntrusionAuditPayload(string payload)
    {
        using JsonDocument document = JsonDocument.Parse(payload);
        JsonElement root = document.RootElement;
        return root.GetProperty("Category").GetString() == "system-security-policy"
            && root.GetProperty("PolicyType").GetString() == "intrusion-detection"
            && root.GetProperty("ChangedBy").GetString() == "security-admin"
            && root.GetProperty("Before").GetProperty("TrustedClientIps").GetArrayLength() == 1
            && root.GetProperty("After").GetProperty("TrustedClientIps").GetArrayLength() == 2;
    }
}
