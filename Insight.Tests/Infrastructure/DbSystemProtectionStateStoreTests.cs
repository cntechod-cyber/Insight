using FluentAssertions;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 数据库系统保护状态存储测试。
/// </summary>
[TestFixture]
public class DbSystemProtectionStateStoreTests
{
    [Test]
    public void Should_ReturnDefaultState_When_RecordDoesNotExist()
    {
        using SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();
        ServiceProvider provider = BuildProvider(connection);
        var store = new DbSystemProtectionStateStore(provider.GetRequiredService<IServiceScopeFactory>());

        SystemProtectionStateSnapshot snapshot = store.GetCurrent();

        snapshot.Mode.Should().Be(SystemProtectionMode.Normal);
        snapshot.Reason.Should().Be("system initialized");
    }

    [Test]
    public void Should_PersistState_When_SetModeCalled()
    {
        using SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();
        ServiceProvider provider = BuildProvider(connection);
        var store = new DbSystemProtectionStateStore(provider.GetRequiredService<IServiceScopeFactory>());
        DateTime updatedAtUtc = DateTime.UtcNow;

        store.SetMode(SystemProtectionMode.ReadOnlyDegraded, "watchdog trigger", updatedAtUtc);
        SystemProtectionStateSnapshot snapshot = store.GetCurrent();

        snapshot.Mode.Should().Be(SystemProtectionMode.ReadOnlyDegraded);
        snapshot.Reason.Should().Be("watchdog trigger");
        snapshot.UpdatedAtUtc.Should().Be(updatedAtUtc);
    }

    [Test]
    public void Should_RecordHistory_When_SetModeCalled()
    {
        using SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();
        ServiceProvider provider = BuildProvider(connection);
        var store = new DbSystemProtectionStateStore(provider.GetRequiredService<IServiceScopeFactory>());
        DateTime updatedAtUtc = DateTime.UtcNow;

        store.SetMode(SystemProtectionMode.EmergencyLocked, "intrusion detected", updatedAtUtc, "watchdog");

        using IServiceScope scope = provider.CreateScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        SystemProtectionStateHistory? history = dbContext.SystemProtectionStateHistories.SingleOrDefault();
        history.Should().NotBeNull();
        history!.Mode.Should().Be(SystemProtectionMode.EmergencyLocked);
        history.Reason.Should().Be("intrusion detected");
        history.ChangedBy.Should().Be("watchdog");
        history.ChangedAtUtc.Should().Be(updatedAtUtc);
    }

    /// <summary>
    /// 构造测试服务提供者。
    /// </summary>
    /// <param name="connection">SQLite 内存连接。</param>
    /// <returns>服务提供者。</returns>
    private static ServiceProvider BuildProvider(SqliteConnection connection)
    {
        ServiceCollection services = new();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
        ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.Database.EnsureCreated();
        return provider;
    }
}

