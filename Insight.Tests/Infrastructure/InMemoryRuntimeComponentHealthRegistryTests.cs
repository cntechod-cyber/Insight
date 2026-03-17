using FluentAssertions;
using Insight.Application.Core.Enums;
using Insight.Infrastructure.Core.Resilience.Services;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 内存运行时组件健康注册表测试。
/// </summary>
[TestFixture]
public class InMemoryRuntimeComponentHealthRegistryTests
{
    /// <summary>
    /// 测试进度推进时会更新最后进度时间。
    /// </summary>
    [Test]
    public void Should_UpdateLastProgressUtc_When_ProgressValueIncreased()
    {
        InMemoryRuntimeComponentHealthRegistry registry = new();
        DateTime firstTime = new(2026, 3, 17, 0, 0, 0, DateTimeKind.Utc);
        DateTime secondTime = firstTime.AddMinutes(1);

        registry.ReportHeartbeat("worker-a", RuntimeComponentType.BackgroundWorker, firstTime, "started");
        registry.ReportProgress("worker-a", RuntimeComponentType.BackgroundWorker, 1, firstTime, 0, 15, "first");
        registry.ReportProgress("worker-a", RuntimeComponentType.BackgroundWorker, 2, secondTime, 0, 16, "second");

        var snapshot = registry.GetSnapshots().Single();
        snapshot.LastProgressUtc.Should().Be(secondTime);
        snapshot.ProgressValue.Should().Be(2);
        snapshot.LastExecutionLatencyMs.Should().Be(16);
    }

    /// <summary>
    /// 测试状态更新后会反映到快照中。
    /// </summary>
    [Test]
    public void Should_UpdateState_When_RuntimeStateChanged()
    {
        InMemoryRuntimeComponentHealthRegistry registry = new();
        registry.ReportHeartbeat("worker-b", RuntimeComponentType.BackgroundWorker, DateTime.UtcNow, "started");

        registry.UpdateState("worker-b", RuntimeComponentState.Stalled);

        registry.GetSnapshots().Single().State.Should().Be(RuntimeComponentState.Stalled);
    }
}
