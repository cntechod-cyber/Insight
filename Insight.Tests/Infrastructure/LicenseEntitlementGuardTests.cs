using FluentAssertions;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services.Security;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using License = Insight.Models.Entities.License;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class LicenseEntitlementGuardTests
{
    [Test]
    public async Task Should_Allow_When_ModuleAndFeatureAreLicensed()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.Licenses.AddAsync(new License
        {
            LicenseKey = "LIC-ENTITLE-001",
            Status = LicenseStatus.Active,
            ExpiresAt = DateTime.UtcNow.AddDays(5),
            LicensedModules = "departments,audits",
            LicensedFeatures = "departments.read,audits.read",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var guard = new LicenseEntitlementGuard(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await guard.CheckAsync(new[] { "departments.read" }, CancellationToken.None);

        result.IsAllowed.Should().BeTrue();
    }

    [Test]
    public async Task Should_Allow_When_RequestUsesExemptBuiltInPermissions_AndNoLicenseExists()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var entitlementOptions = Options.Create(new LicenseEntitlementOptions());
        var guard = new LicenseEntitlementGuard(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            entitlementOptions);

        var result = await guard.CheckAsync(new[] { "users.read", "roles.read", "permissions.read" }, CancellationToken.None);

        result.IsAllowed.Should().BeTrue();
    }

    [Test]
    public async Task Should_Deny_When_RequestUsesBusinessPermission_AndNoLicenseExists()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var entitlementOptions = Options.Create(new LicenseEntitlementOptions());
        var guard = new LicenseEntitlementGuard(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            entitlementOptions);

        var result = await guard.CheckAsync(new[] { "departments.read" }, CancellationToken.None);

        result.IsAllowed.Should().BeFalse();
        result.ErrorCode.Should().Be("LICENSE_ENTITLEMENT_NOT_FOUND");
    }

    [Test]
    public async Task Should_Deny_When_ModuleNotLicensed()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.Licenses.AddAsync(new License
        {
            LicenseKey = "LIC-ENTITLE-002",
            Status = LicenseStatus.Active,
            ExpiresAt = DateTime.UtcNow.AddDays(5),
            LicensedModules = "departments",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var guard = new LicenseEntitlementGuard(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await guard.CheckAsync(new[] { "audits.read" }, CancellationToken.None);

        result.IsAllowed.Should().BeFalse();
        result.ErrorCode.Should().Be("LICENSE_MODULE_NOT_LICENSED");
    }

    [Test]
    public async Task Should_Deny_When_FeatureNotLicensed()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.Licenses.AddAsync(new License
        {
            LicenseKey = "LIC-ENTITLE-003",
            Status = LicenseStatus.Active,
            ExpiresAt = DateTime.UtcNow.AddDays(5),
            LicensedFeatures = "departments.read",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var guard = new LicenseEntitlementGuard(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await guard.CheckAsync(new[] { "departments.write" }, CancellationToken.None);

        result.IsAllowed.Should().BeFalse();
        result.ErrorCode.Should().Be("LICENSE_FEATURE_NOT_LICENSED");
    }

    [Test]
    public async Task Should_Deny_When_DailyQuotaExceeded()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.Licenses.AddAsync(new License
        {
            LicenseKey = "LIC-ENTITLE-004",
            Status = LicenseStatus.Active,
            ExpiresAt = DateTime.UtcNow.AddDays(5),
            MaxDailyRequests = 1,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var guard = new LicenseEntitlementGuard(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var first = await guard.CheckAsync(new[] { "departments.read" }, CancellationToken.None);
        var second = await guard.CheckAsync(new[] { "departments.read" }, CancellationToken.None);

        first.IsAllowed.Should().BeTrue();
        second.IsAllowed.Should().BeFalse();
        second.ErrorCode.Should().Be("LICENSE_DAILY_QUOTA_EXCEEDED");
    }

    [Test]
    public async Task Should_Deny_When_ConcurrentSessionsExceeded()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.Licenses.AddAsync(new License
        {
            LicenseKey = "LIC-ENTITLE-005",
            Status = LicenseStatus.Active,
            ExpiresAt = DateTime.UtcNow.AddDays(5),
            MaxConcurrentSessions = 1,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.UserSessions.AddRangeAsync(
            new UserSession
            {
                UserId = "u-1",
                TokenHash = "th-1",
                TokenSalt = "ts-1",
                SessionVersion = "v1",
                ExpiresAtUtc = DateTime.UtcNow.AddHours(2),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new UserSession
            {
                UserId = "u-2",
                TokenHash = "th-2",
                TokenSalt = "ts-2",
                SessionVersion = "v1",
                ExpiresAtUtc = DateTime.UtcNow.AddHours(2),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var guard = new LicenseEntitlementGuard(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await guard.CheckAsync(new[] { "departments.read" }, CancellationToken.None);

        result.IsAllowed.Should().BeFalse();
        result.ErrorCode.Should().Be("LICENSE_MAX_CONCURRENT_SESSIONS_EXCEEDED");
    }
}
