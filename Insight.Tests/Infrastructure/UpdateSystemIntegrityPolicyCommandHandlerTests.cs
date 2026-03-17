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
/// 更新系统完整性策略命令处理器测试。
/// </summary>
[TestFixture]
public class UpdateSystemIntegrityPolicyCommandHandlerTests
{
    /// <summary>
    /// 测试保存策略时会写入安全审计 Outbox。
    /// </summary>
    [Test]
    public async Task Should_WriteSecurityAuditOutbox_When_IntegrityPolicyUpdated()
    {
        Mock<ISystemIntegrityPolicyStore> policyStore = new();
        policyStore.Setup(item => item.GetCurrent())
            .Returns(new SystemIntegrityPolicySnapshot(
                new[] { "Logging" },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<SystemIntegrityMaintenanceWindow>(),
                new DateTime(2026, 3, 16, 0, 0, 0, DateTimeKind.Utc),
                "seed"));
        Mock<IAuditOutboxWriter> auditOutboxWriter = new();
        Mock<IUnitOfWork> unitOfWork = new();
        FrozenTimeProvider timeProvider = new();
        timeProvider.Freeze(new DateTime(2026, 3, 17, 1, 2, 3, DateTimeKind.Utc));
        UpdateSystemIntegrityPolicyCommandHandler handler = new(policyStore.Object, auditOutboxWriter.Object, unitOfWork.Object, timeProvider);

        var result = await handler.HandleAsync(new UpdateSystemIntegrityPolicyCommand
        {
            AllowedConfigurationChanges = new[] { "Logging", "ConnectionStrings" },
            AllowedFileChanges = new[] { "appsettings.json" },
            AllowedTableChanges = new[] { "Users" },
            MaintenanceWindows = new[]
            {
                new SystemIntegrityMaintenanceWindow(
                    new DateTime(2026, 3, 18, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 3, 18, 2, 0, 0, DateTimeKind.Utc),
                    "deploy",
                    new[] { "appsettings.json" })
            },
            UpdatedBy = "security-admin"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        policyStore.Verify(item => item.Save(It.Is<SystemIntegrityPolicySnapshot>(snapshot =>
            snapshot.UpdatedBy == "security-admin" &&
            snapshot.AllowedConfigurationChanges.Contains("ConnectionStrings"))), Times.Once);
        auditOutboxWriter.Verify(item => item.WriteAsync(
            "SystemIntegrityPolicy.Updated",
            It.Is<string>(payload => HasIntegrityAuditPayload(payload)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// 判断完整性策略审计负载是否包含关键字段。
    /// </summary>
    /// <param name="payload">审计负载。</param>
    /// <returns>如果负载有效则返回 true。</returns>
    private static bool HasIntegrityAuditPayload(string payload)
    {
        using JsonDocument document = JsonDocument.Parse(payload);
        JsonElement root = document.RootElement;
        return root.GetProperty("Category").GetString() == "system-security-policy"
            && root.GetProperty("PolicyType").GetString() == "system-integrity"
            && root.GetProperty("ChangedBy").GetString() == "security-admin"
            && root.GetProperty("Before").GetProperty("AllowedConfigurationChanges").GetArrayLength() == 1
            && root.GetProperty("After").GetProperty("AllowedConfigurationChanges").GetArrayLength() == 2;
    }
}
