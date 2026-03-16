using FluentAssertions;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetRolePermissionsQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnFailure_When_RoleNameMissing()
    {
        await using var context = CreateContext("role-permissions-missing");
        var handler = new GetRolePermissionsQueryHandler(context);

        var result = await handler.HandleAsync(new GetRolePermissionsQuery { RoleName = " " }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROLE_NAME_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnOrderedPermissions()
    {
        await using var context = CreateContext("role-permissions-ordered");
        context.PermissionResources.Add(new PermissionResource
        {
            ResourceKey = "permission:perm.a",
            Name = "perm.a",
            DisplayName = "a",
            ResourceType = 3,
            Module = "module",
            PermissionName = "perm.a",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        int resourceId = context.PermissionResources.Single().Id;
        context.RolePermissionBindings.AddRange(
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "perm.z",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "legacy.perm",
                ResourceId = resourceId,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var handler = new GetRolePermissionsQueryHandler(context);

        var result = await handler.HandleAsync(new GetRolePermissionsQuery { RoleName = "admin" }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().ContainInOrder(new[] { "perm.a", "perm.z" });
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


