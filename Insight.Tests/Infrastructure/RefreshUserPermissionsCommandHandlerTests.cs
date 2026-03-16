using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class RefreshUserPermissionsCommandHandlerTests
{
    [Test]
    public async Task Should_ReturnFailure_When_UserIdMissing()
    {
        await using var context = CreateContext("refresh-user-id-missing");
        var store = new Mock<IUserPermissionSessionVersionStore>();
        var handler = new RefreshUserPermissionsCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            store.Object);

        var result = await handler.HandleAsync(new RefreshUserPermissionsCommand
        {
            UserId = " "
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_ID_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnFailure_When_UserNotFound()
    {
        await using var context = CreateContext("refresh-user-not-found");
        var store = new Mock<IUserPermissionSessionVersionStore>();
        var handler = new RefreshUserPermissionsCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            store.Object);

        var result = await handler.HandleAsync(new RefreshUserPermissionsCommand
        {
            UserId = "u-none"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnDistinctPermissions_When_UserExists()
    {
        await using var context = CreateContext("refresh-user-success");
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
            DisplayName = "用户1",
            Email = "u1@test.local",
            Roles = "admin,operator,admin",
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
        var store = new Mock<IUserPermissionSessionVersionStore>();
        store.Setup(x => x.RefreshAsync("u-1", It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var handler = new RefreshUserPermissionsCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            store.Object);

        var result = await handler.HandleAsync(new RefreshUserPermissionsCommand
        {
            UserId = "u-1"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.UserId.Should().Be("u-1");
        result.Value.Roles.Should().BeEquivalentTo("admin", "operator");
        result.Value.PermissionNames.Should().BeEquivalentTo("roles.read", "users.read");
        result.Value.SessionVersion.Should().Be("ver-001");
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


