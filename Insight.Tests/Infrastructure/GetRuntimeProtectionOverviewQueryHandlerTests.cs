using FluentAssertions;
using Insight.Application.Core.Enums;
using Insight.Application.Core.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Infrastructure.Modules.SystemManagement.Handlers;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Insight.Models.Enums;
using Insight.Shared.Time.Implementations;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 运行时保护总览查询处理器测试。
/// </summary>
[TestFixture]
public class GetRuntimeProtectionOverviewQueryHandlerTests
{
    /// <summary>
    /// 测试处理器会聚合系统、模块、组件和事件信息。
    /// </summary>
    [Test]
    public async Task Should_ReturnRuntimeProtectionOverview_When_DataExists()
    {
        FrozenTimeProvider timeProvider = new();
        DateTime now = new(2026, 3, 17, 5, 0, 0, DateTimeKind.Utc);
        timeProvider.Freeze(now);
        InMemoryRuntimeComponentHealthRegistry componentRegistry = new();
        componentRegistry.ReportFailure("RabbitMqPublishExecutor", RuntimeComponentType.ExternalDependency, now, "timeout");
        InMemoryModuleProtectionStateStore moduleStore = new();
        moduleStore.SetMode("UserManagement", ModuleProtectionMode.ReadOnlyDegraded, "runtime-health:users", now, "test");
        InMemorySystemProtectionStateStore systemStore = new();
        systemStore.SetMode(SystemProtectionMode.ReadOnlyDegraded, "auto-protection:runtime-health:rabbitmq", now, "test");
        InMemoryRuntimeProtectionEventStore eventStore = new();
        eventStore.Record(new RuntimeProtectionEventEntry(RuntimeProtectionEventKind.RecoveryAttempted, "RabbitMqPublishExecutor", "Platform", "attempt", now));
        GetRuntimeProtectionOverviewQueryHandler handler = new(componentRegistry, moduleStore, systemStore, eventStore, timeProvider);

        var result = await handler.HandleAsync(new GetRuntimeProtectionOverviewQuery { EventLimit = 10 }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.SystemProtection.Mode.Should().Be(SystemProtectionMode.ReadOnlyDegraded);
        result.Value.ModuleProtections.Should().ContainSingle(item => item.ModuleName == "UserManagement");
        result.Value.Components.Should().ContainSingle(item => item.ComponentName == "RabbitMqPublishExecutor");
        result.Value.Events.Should().ContainSingle(item => item.Kind == RuntimeProtectionEventKind.RecoveryAttempted);
    }
}
