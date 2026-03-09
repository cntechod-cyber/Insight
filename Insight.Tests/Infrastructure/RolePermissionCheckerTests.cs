using FluentAssertions;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Security;
using Insight.Models.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class RolePermissionCheckerTests
{
    [Test]
    public async Task Should_ReturnFalse_When_RolesOrPermissionsMissing()
    {
        await using AppDbContext dbContext = await CreateDbContextAsync();
        RolePermissionChecker checker = new(dbContext);

        bool resultWithEmptyRoles = await checker.HasAnyPermissionAsync(Array.Empty<string>(), new[] { "users.read" }, CancellationToken.None);
        bool resultWithEmptyPermissions = await checker.HasAnyPermissionAsync(new[] { "admin" }, Array.Empty<string>(), CancellationToken.None);

        resultWithEmptyRoles.Should().BeFalse();
        resultWithEmptyPermissions.Should().BeFalse();
    }

    [Test]
    public async Task Should_ReturnTrue_When_MatchedByNormalizedRoleAndPermission()
    {
        await using AppDbContext dbContext = await CreateDbContextAsync();
        dbContext.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "admin",
            PermissionName = "users.read"
        });
        await dbContext.SaveChangesAsync();
        RolePermissionChecker checker = new(dbContext);

        bool result = await checker.HasAnyPermissionAsync(
            new[] { " admin ", "admin" },
            new[] { " users.read ", "users.read" },
            CancellationToken.None);

        result.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnFalse_When_NoPermissionBindingMatched()
    {
        await using AppDbContext dbContext = await CreateDbContextAsync();
        dbContext.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "operator",
            PermissionName = "users.read"
        });
        await dbContext.SaveChangesAsync();
        RolePermissionChecker checker = new(dbContext);

        bool result = await checker.HasAnyPermissionAsync(
            new[] { "admin" },
            new[] { "users.delete" },
            CancellationToken.None);

        result.Should().BeFalse();
    }

    private static async Task<AppDbContext> CreateDbContextAsync()
    {
        SqliteConnection connection = new("DataSource=:memory:");
        await connection.OpenAsync();
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        AppDbContext dbContext = new(options);
        await dbContext.Database.EnsureCreatedAsync();
        return dbContext;
    }
}
