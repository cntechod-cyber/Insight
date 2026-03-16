using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GrantRolePermissionCommandHandlerTests
{
    [Test]
    public async Task Should_ReturnFailure_When_RoleNameMissing()
    {
        await using var context = CreateContext("grant-permission-role-missing");
        var handler = CreateHandler(context, "perm.read");

        var result = await handler.HandleAsync(new GrantRolePermissionCommand { RoleName = " ", PermissionName = "perm.read" }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROLE_NAME_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnFailure_When_PermissionNameMissing()
    {
        await using var context = CreateContext("grant-permission-name-missing");
        var handler = CreateHandler(context, "perm.read");

        var result = await handler.HandleAsync(new GrantRolePermissionCommand { RoleName = "admin", PermissionName = " " }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("PERMISSION_NAME_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnFailure_When_PermissionUnknown()
    {
        await using var context = CreateContext("grant-permission-unknown");
        var handler = CreateHandler(context, "perm.read");

        var result = await handler.HandleAsync(new GrantRolePermissionCommand { RoleName = "admin", PermissionName = "perm.unknown" }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("PERMISSION_NOT_FOUND");
    }

    [Test]
    public async Task Should_GrantPermission_When_NotGranted()
    {
        await using var context = CreateContext("grant-permission-new");
        context.PermissionResources.Add(new PermissionResource
        {
            ResourceKey = "permission:perm.read",
            Name = "perm.read",
            DisplayName = "read",
            ResourceType = 3,
            Module = "module",
            PermissionName = "perm.read",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, "perm.read");

        var result = await handler.HandleAsync(new GrantRolePermissionCommand { RoleName = "admin", PermissionName = "perm.read" }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        context.RolePermissionBindings.Should().ContainSingle(binding => binding.RoleName == "admin" && binding.PermissionName == "perm.read");
        context.RolePermissionBindings.Single().ResourceId.Should().BeGreaterThan(0);
        result.Value!.PermissionNames.Should().Contain("perm.read");
    }

    [Test]
    public async Task Should_ReturnExistingPermissions_When_AlreadyGranted()
    {
        await using var context = CreateContext("grant-permission-existing");
        context.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "admin",
            PermissionName = "perm.read",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, "perm.read");

        var result = await handler.HandleAsync(new GrantRolePermissionCommand { RoleName = "admin", PermissionName = "perm.read" }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.RolePermissionBindings.Should().ContainSingle(binding => binding.RoleName == "admin" && binding.PermissionName == "perm.read");
    }

    private static GrantRolePermissionCommandHandler CreateHandler(AppDbContext context, string permissionName)
    {
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var registry = new Mock<IModulePermissionRegistry>();
        registry.Setup(x => x.GetAll()).Returns(new[] { new PermissionDefinition(permissionName, "desc", "module") });
        var sessionStore = new Mock<IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        return new GrantRolePermissionCommandHandler(context, unitOfWork, registry.Object, sessionStore.Object);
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


