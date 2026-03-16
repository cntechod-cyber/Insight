using FluentAssertions;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetUserEffectivePermissionsQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnFailure_When_UserIdMissing()
    {
        await using var context = CreateContext("user-effective-missing");
        var handler = new GetUserEffectivePermissionsQueryHandler(context);

        var result = await handler.HandleAsync(
            new GetUserEffectivePermissionsQuery { UserId = " " },
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_ID_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnDistinctPermissions_When_UserHasMultipleRoles()
    {
        await using var context = CreateContext("user-effective-roles");
        context.PermissionResources.Add(new PermissionResource
        {
            ResourceKey = "permission:roles.read",
            Name = "roles.read",
            DisplayName = "roles.read",
            ResourceType = 3,
            Module = "module",
            PermissionName = "roles.read",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        int resourceId = context.PermissionResources.Single().Id;
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-1",
            DisplayName = "User One",
            Email = "u1@test.local",
            Roles = "admin,operator",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        context.RolePermissionBindings.AddRange(
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "users.read",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "operator",
                PermissionName = "users.read",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "operator",
                PermissionName = "legacy.roles.read",
                ResourceId = resourceId,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var handler = new GetUserEffectivePermissionsQueryHandler(context);

        var result = await handler.HandleAsync(
            new GetUserEffectivePermissionsQuery { UserId = "u-1" },
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEquivalentTo(new[] { "roles.read", "users.read" });
    }

    [Test]
    public async Task Should_ReturnNullSummary_When_UserNotFound()
    {
        await using var context = CreateContext("user-effective-not-found");
        var handler = new GetUserEffectivePermissionsQueryHandler(context);

        var result = await handler.HandleAsync(
            new GetUserEffectivePermissionsQuery { UserId = "u-none" },
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
    }

    [Test]
    public async Task Should_ReturnEmptyPermissions_When_UserHasNoRoles()
    {
        await using var context = CreateContext("user-effective-no-roles");
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-empty-role",
            DisplayName = "No Role",
            Email = "norole@test.local",
            Roles = " ",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = new GetUserEffectivePermissionsQueryHandler(context);

        var result = await handler.HandleAsync(
            new GetUserEffectivePermissionsQuery { UserId = "u-empty-role" },
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Roles.Should().BeEmpty();
        result.Value.PermissionNames.Should().BeEmpty();
    }

    [Test]
    public async Task Should_IgnoreDeletedBindings_When_QueryEffectivePermissions()
    {
        await using var context = CreateContext("user-effective-deleted-binding");
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-del-binding",
            DisplayName = "Deleted Binding",
            Email = "delbinding@test.local",
            Roles = "admin",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        context.RolePermissionBindings.AddRange(
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "users.read",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "users.delete",
                IsDeleted = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var handler = new GetUserEffectivePermissionsQueryHandler(context);

        var result = await handler.HandleAsync(
            new GetUserEffectivePermissionsQuery { UserId = "u-del-binding" },
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEquivalentTo(new[] { "users.read" });
    }

    private static AppDbContext CreateContext(string name)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}


