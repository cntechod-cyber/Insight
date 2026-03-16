using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 角色权限种子状态存储测试。
/// </summary>
[TestFixture]
public class RolePermissionSeedStatusStoreTests
{
    /// <summary>
    /// 测试上报状态时会清洗字符串并保留耗时值。
    /// </summary>
    [Test]
    public void Should_NormalizeStatusFields_When_ReportCalled()
    {
        IRolePermissionSeedStatusStore store = new RolePermissionSeedStatusStore();

        store.Report(" seeded ", 3, " ok ", 25);
        RolePermissionSeedStatusSnapshot snapshot = store.GetSnapshot();

        snapshot.State.Should().Be("seeded");
        snapshot.AddedCount.Should().Be(3);
        snapshot.Reason.Should().Be("ok");
        snapshot.DurationMs.Should().Be(25);
    }

    /// <summary>
    /// 测试负耗时会被归一化为零。
    /// </summary>
    [Test]
    public void Should_ResetNegativeDurationToZero_When_ReportCalled()
    {
        IRolePermissionSeedStatusStore store = new RolePermissionSeedStatusStore();

        store.Report("seeded", 0, "no_changes", -1);
        RolePermissionSeedStatusSnapshot snapshot = store.GetSnapshot();

        snapshot.DurationMs.Should().Be(0);
    }
}


