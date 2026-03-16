using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Core.Services;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Insight.Models.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 角色权限初始化器测试。
/// </summary>
[TestFixture]
public class RolePermissionSeedInitializerTests
{
    /// <summary>
    /// 测试初始化器写入默认角色权限绑定。
    /// </summary>
    [Test]
    public async Task Should_SeedRolePermissions_When_SeedExecuted()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var initializer = new RolePermissionSeedInitializer(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            new ModulePermissionRegistry(new ModulePermissionScanner()),
            new Mock<ILogger<RolePermissionSeedInitializer>>().Object,
            new RolePermissionSeedStatusStore());

        await initializer.SeedAsync(CancellationToken.None);

        context.RolePermissionBindings.Should().Contain(item => item.RoleName == "admin" && item.PermissionName == "users.create");
        context.RolePermissionBindings.Should().Contain(item => item.RoleName == "operator" && item.PermissionName == "users.read");
        context.RolePermissionBindings.Should().NotContain(item => item.RoleName == "operator" && item.PermissionName == "users.create");
        context.PermissionResources.Should().Contain(item => item.ResourceKey == "module:PermissionManagement");
        context.PermissionResources.Should().Contain(item => item.ResourceKey == "permission:permissions.grant");
        context.RolePermissionBindings.Where(item => !string.IsNullOrWhiteSpace(item.PermissionName))
            .Should()
            .OnlyContain(item => item.ResourceId.HasValue);
    }

    /// <summary>
    /// 测试重复执行初始化不会产生重复绑定。
    /// </summary>
    [Test]
    public async Task Should_NotDuplicateRolePermissions_When_SeedExecutedTwice()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var initializer = new RolePermissionSeedInitializer(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            new ModulePermissionRegistry(new ModulePermissionScanner()),
            new Mock<ILogger<RolePermissionSeedInitializer>>().Object,
            new RolePermissionSeedStatusStore());

        await initializer.SeedAsync(CancellationToken.None);
        await initializer.SeedAsync(CancellationToken.None);

        int totalCount = await context.RolePermissionBindings.CountAsync();
        int distinctCount = await context.RolePermissionBindings
            .Select(item => new { item.RoleName, item.PermissionName })
            .Distinct()
            .CountAsync();
        totalCount.Should().Be(distinctCount);
        int totalResourceCount = await context.PermissionResources.CountAsync();
        int distinctResourceCount = await context.PermissionResources
            .Select(item => item.ResourceKey)
            .Distinct()
            .CountAsync();
        totalResourceCount.Should().Be(distinctResourceCount);
    }

    [Test]
    public async Task Should_ReportStatus_When_SeedExecuted()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        IRolePermissionSeedStatusStore statusStore = new RolePermissionSeedStatusStore();
        var initializer = new RolePermissionSeedInitializer(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            new ModulePermissionRegistry(new ModulePermissionScanner()),
            new Mock<ILogger<RolePermissionSeedInitializer>>().Object,
            statusStore);

        await initializer.SeedAsync(CancellationToken.None);

        RolePermissionSeedStatusSnapshot snapshot = statusStore.GetSnapshot();
        snapshot.State.Should().Be("seeded");
        snapshot.Reason.Should().Be("ok");
        snapshot.DurationMs.Should().BeGreaterThanOrEqualTo(0);
    }

    [Test]
    public async Task Should_ReportSkipped_When_NoPermissions()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var registry = new Mock<IModulePermissionRegistry>();
        registry.Setup(x => x.GetAll()).Returns(Array.Empty<PermissionDefinition>());
        IRolePermissionSeedStatusStore statusStore = new RolePermissionSeedStatusStore();
        var initializer = new RolePermissionSeedInitializer(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            registry.Object,
            new Mock<ILogger<RolePermissionSeedInitializer>>().Object,
            statusStore);

        await initializer.SeedAsync(CancellationToken.None);

        RolePermissionSeedStatusSnapshot snapshot = statusStore.GetSnapshot();
        snapshot.State.Should().Be("skipped");
        snapshot.Reason.Should().Be("no_permissions");
    }

    [Test]
    public async Task Should_ReportNoChanges_When_AllBindingsExist()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.RolePermissionBindings.AddRangeAsync(
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "perm.read",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "operator",
                PermissionName = "perm.read",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var registry = new Mock<IModulePermissionRegistry>();
        registry.Setup(x => x.GetAll()).Returns(new[]
        {
            new PermissionDefinition("perm.read", "read", "test")
        });
        IRolePermissionSeedStatusStore statusStore = new RolePermissionSeedStatusStore();
        var initializer = new RolePermissionSeedInitializer(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            registry.Object,
            new Mock<ILogger<RolePermissionSeedInitializer>>().Object,
            statusStore);

        await initializer.SeedAsync(CancellationToken.None);

        RolePermissionSeedStatusSnapshot snapshot = statusStore.GetSnapshot();
        snapshot.State.Should().Be("seeded");
        snapshot.Reason.Should().Be("ok");
        context.RoleDefinitions.Should().Contain(item => item.RoleName == "admin");
    }
}


