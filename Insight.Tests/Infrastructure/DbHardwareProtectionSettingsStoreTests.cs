using FluentAssertions;
using Insight.Application.Models;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 数据库硬件保护设置存储测试。
/// </summary>
[TestFixture]
public class DbHardwareProtectionSettingsStoreTests
{
    [Test]
    public void Should_ReturnDefaultSettings_When_RecordDoesNotExist()
    {
        using SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();
        ServiceProvider provider = BuildProvider(connection);
        var store = new DbHardwareProtectionSettingsStore(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new HardwareIntegrityOptions { BaselineFilePath = "hardware-baseline.json", AutoInitializeBaseline = true }),
            Options.Create(new FileIntegrityBaselineOptions { Enabled = true, BaselineFilePath = "integrity-baseline.json", MaxReportedIssues = 8 }),
            Options.Create(new HardwareWatchdogOptions { Enabled = true, IntervalSeconds = 45, MissedHeartbeatThreshold = 3 }));

        HardwareProtectionSettingsSnapshot snapshot = store.GetCurrent();

        snapshot.HardwareGuardEnabled.Should().BeTrue();
        snapshot.FileIntegrityBaselineFilePath.Should().Be("integrity-baseline.json");
        snapshot.HardwareWatchdogIntervalSeconds.Should().Be(45);
    }

    [Test]
    public void Should_PersistSettings_When_SetCurrentCalled()
    {
        using SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();
        ServiceProvider provider = BuildProvider(connection);
        var store = new DbHardwareProtectionSettingsStore(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new HardwareIntegrityOptions()),
            Options.Create(new FileIntegrityBaselineOptions()),
            Options.Create(new HardwareWatchdogOptions()));

        store.SetCurrent(new HardwareProtectionSettingsSnapshot
        {
            HardwareGuardEnabled = true,
            HardwareValidationEnabled = false,
            RuntimeFileIntegrityCheckEnabled = true,
            FailClosedOnCheckError = true,
            HardwareBaselineFilePath = "custom-hardware-baseline.json",
            AutoInitializeHardwareBaseline = false,
            FileIntegrityEnabled = true,
            FailStartupOnIntegrityViolation = true,
            FileIntegrityBaselineFilePath = "custom-integrity-baseline.json",
            FileIntegrityMaxReportedIssues = 5,
            HardwareWatchdogEnabled = false,
            HardwareWatchdogIntervalSeconds = 90,
            HardwareWatchdogMissedHeartbeatThreshold = 4,
            UpdatedAtUtc = DateTime.UtcNow,
            UpdatedBy = "admin"
        }, "admin", DateTime.UtcNow);

        HardwareProtectionSettingsSnapshot snapshot = store.GetCurrent();

        snapshot.HardwareValidationEnabled.Should().BeFalse();
        snapshot.HardwareBaselineFilePath.Should().Be("custom-hardware-baseline.json");
        snapshot.HardwareWatchdogEnabled.Should().BeFalse();
        snapshot.HardwareWatchdogMissedHeartbeatThreshold.Should().Be(4);
        snapshot.UpdatedBy.Should().Be("admin");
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