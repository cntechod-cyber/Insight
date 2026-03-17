using FluentAssertions;
using Insight.Application.Core.Enums;
using Insight.Application.Core.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Infrastructure.Modules.SystemManagement.Handlers;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Insight.Models.Enums;
using Insight.Shared.Pagination.Models;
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

        var result = await handler.HandleAsync(new GetRuntimeProtectionOverviewQuery
        {
            ComponentPage = 1,
            ComponentPageSize = 10,
            EventPage = 1,
            EventPageSize = 10
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.SystemProtection.Mode.Should().Be(SystemProtectionMode.ReadOnlyDegraded);
        result.Value.ModuleProtections.Should().ContainSingle(item => item.ModuleName == "UserManagement");
        result.Value.Components.Should().BeOfType<PaginatedResult<RuntimeComponentHealthSnapshot>>();
        result.Value.Components.Items.Should().ContainSingle(item => item.ComponentName == "RabbitMqPublishExecutor");
        result.Value.Events.Should().BeOfType<PaginatedResult<RuntimeProtectionEventEntry>>();
        result.Value.Events.Items.Should().ContainSingle(item => item.Kind == RuntimeProtectionEventKind.RecoveryAttempted);
    }

    /// <summary>
    /// 测试处理器会按组件和事件筛选条件返回分页结果。
    /// </summary>
    [Test]
    public async Task Should_FilterAndPaginateRuntimeProtectionOverview_When_QueryConditionsProvided()
    {
        FrozenTimeProvider timeProvider = new();
        DateTime now = new(2026, 3, 17, 5, 30, 0, DateTimeKind.Utc);
        timeProvider.Freeze(now);
        InMemoryRuntimeComponentHealthRegistry componentRegistry = new();
        componentRegistry.ReportHeartbeat("AuditOutboxWorker", RuntimeComponentType.BackgroundWorker, now);
        componentRegistry.ReportFailure("RabbitMqPublishExecutor", RuntimeComponentType.ExternalDependency, now, "timeout");
        componentRegistry.ReportFailure("RedisCacheService", RuntimeComponentType.ExternalDependency, now, "timeout");
        InMemoryModuleProtectionStateStore moduleStore = new();
        InMemorySystemProtectionStateStore systemStore = new();
        InMemoryRuntimeProtectionEventStore eventStore = new();
        eventStore.Record(new RuntimeProtectionEventEntry(RuntimeProtectionEventKind.RecoveryAttempted, "RabbitMqPublishExecutor", "Platform", "attempt", now));
        eventStore.Record(new RuntimeProtectionEventEntry(RuntimeProtectionEventKind.RecoverySucceeded, "RedisCacheService", "Platform", "succeeded", now.AddMinutes(-1)));
        GetRuntimeProtectionOverviewQueryHandler handler = new(componentRegistry, moduleStore, systemStore, eventStore, timeProvider);

        var result = await handler.HandleAsync(new GetRuntimeProtectionOverviewQuery
        {
            ComponentPage = 1,
            ComponentPageSize = 1,
            ComponentState = RuntimeComponentState.Degraded,
            ComponentType = RuntimeComponentType.ExternalDependency,
            ComponentName = "Rabbit",
            EventPage = 1,
            EventPageSize = 1,
            EventKind = RuntimeProtectionEventKind.RecoveryAttempted,
            EventComponentName = "Rabbit",
            EventModuleName = "Plat"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Components.Items.Should().ContainSingle();
        result.Value.Components.TotalCount.Should().Be(1);
        result.Value.Components.Items[0].ComponentName.Should().Be("RabbitMqPublishExecutor");
        result.Value.Events.Items.Should().ContainSingle();
        result.Value.Events.TotalCount.Should().Be(1);
        result.Value.Events.Items[0].ComponentName.Should().Be("RabbitMqPublishExecutor");
    }
}
