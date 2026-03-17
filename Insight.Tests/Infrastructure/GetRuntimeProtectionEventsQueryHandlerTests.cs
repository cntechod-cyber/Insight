using FluentAssertions;
using Insight.Application.Core.Enums;
using Insight.Application.Core.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Infrastructure.Modules.SystemManagement.Handlers;
using Insight.Shared.Pagination.Models;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 运行时保护事件查询处理器测试。
/// </summary>
[TestFixture]
public class GetRuntimeProtectionEventsQueryHandlerTests
{
    /// <summary>
    /// 测试处理器会按筛选条件返回运行时保护事件分页结果。
    /// </summary>
    [Test]
    public async Task Should_FilterAndPaginateEvents_When_QueryConditionsProvided()
    {
        InMemoryRuntimeProtectionEventStore eventStore = new();
        DateTime now = new(2026, 3, 17, 6, 0, 0, DateTimeKind.Utc);
        eventStore.Record(new RuntimeProtectionEventEntry(RuntimeProtectionEventKind.RecoverySucceeded, "RabbitMqPublishExecutor", "Platform", "kind=RebuildConnection; verified=True; detail=reset", now));
        eventStore.Record(new RuntimeProtectionEventEntry(RuntimeProtectionEventKind.RecoveryFailed, "RedisCacheService", "Platform", "kind=RebuildConnection; verified=False; detail=timeout", now.AddMinutes(-1)));
        GetRuntimeProtectionEventsQueryHandler handler = new(eventStore);

        var result = await handler.HandleAsync(new GetRuntimeProtectionEventsQuery
        {
            Page = 1,
            PageSize = 1,
            EventKind = RuntimeProtectionEventKind.RecoverySucceeded,
            ComponentName = "Rabbit",
            EventModuleName = "Plat",
            FromUtc = now.AddMinutes(-5),
            ToUtc = now.AddMinutes(1)
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeOfType<PaginatedResult<RuntimeProtectionEventEntry>>();
        result.Value!.Items.Should().ContainSingle();
        result.Value.Items[0].ComponentName.Should().Be("RabbitMqPublishExecutor");
        result.Value.TotalCount.Should().Be(1);
    }
}
