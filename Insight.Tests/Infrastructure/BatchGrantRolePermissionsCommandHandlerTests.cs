using FluentAssertions;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Handlers;
using Insight.Infrastructure.Services.UnitOfWork;
using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class BatchGrantRolePermissionsCommandHandlerTests
{
    [Test]
    public async Task Should_ReturnFailure_When_RoleNameMissing()
    {
        await using var context = CreateContext("batch-grant-role-missing");
        var handler = CreateHandler(context, new[] { "perm.read" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = " ",
            PermissionNames = new[] { "perm.read" }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROLE_NAME_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnFailure_When_PermissionUnknown()
    {
        await using var context = CreateContext("batch-grant-permission-unknown");
        var handler = CreateHandler(context, new[] { "perm.read" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = new[] { "perm.unknown" }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("PERMISSION_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReplacePermissions_When_BatchGranted()
    {
        await using var context = CreateContext("batch-grant-replace");
        context.RolePermissionBindings.AddRange(
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "perm.a",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "perm.b",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "perm.b", "perm.c" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = new[] { "perm.b", "perm.c" }
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEquivalentTo("perm.b", "perm.c");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "perm.b");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "perm.c");
        context.RolePermissionBindings.Should().NotContain(item => item.PermissionName == "perm.a");
    }

    [Test]
    public async Task Should_ClearPermissions_When_EmptyPermissionsProvided()
    {
        await using var context = CreateContext("batch-grant-clear");
        context.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "admin",
            PermissionName = "perm.a",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "perm.a" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = Array.Empty<string>()
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEmpty();
        context.RolePermissionBindings.Should().BeEmpty();
    }

    private static BatchGrantRolePermissionsCommandHandler CreateHandler(
        AppDbContext context,
        IEnumerable<string> permissions)
    {
        var unitOfWork = new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context);
        var registry = new Mock<IModulePermissionRegistry>();
        registry.Setup(x => x.GetAll()).Returns(
            permissions.Select(item => new PermissionDefinition(item, "desc", "module")).ToArray());
        return new BatchGrantRolePermissionsCommandHandler(context, unitOfWork, registry.Object);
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
