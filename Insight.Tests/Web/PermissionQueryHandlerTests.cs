using FluentAssertions;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Web;

/// <summary>
/// 权限查询处理器测试。
/// </summary>
[TestFixture]
public class PermissionQueryHandlerTests
{
    /// <summary>
    /// 测试角色存在时返回角色权限。
    /// </summary>
    [Test]
    public async Task Should_ReturnRolePermissions_When_RoleExists()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("get-role-permissions")
            .Options;
        await using var context = new AppDbContext(options);
        context.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "operator",
            PermissionName = "users.read",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new GetRolePermissionsQueryHandler(context);

        var result = await handler.HandleAsync(
            new GetRolePermissionsQuery { RoleName = "operator" },
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().Contain("users.read");
    }

    /// <summary>
    /// 测试扫描器可返回权限目录定义。
    /// </summary>
    [Test]
    public async Task Should_ReturnPermissionCatalog_When_ScannerProvidesDefinitions()
    {
        var handler = new GetPermissionCatalogQueryHandler(
            new global::Insight.Application.Core.Services.ModulePermissionRegistry(
                new global::Insight.Application.Core.Services.ModulePermissionScanner()));

        var result = await handler.HandleAsync(new GetPermissionCatalogQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Should().Contain(item => item.Name == "users.read");
        result.Value.Should().Contain(item => item.Name == "permissions.grant");
    }

    /// <summary>
    /// 测试扫描器可返回权限树定义。
    /// </summary>
    [Test]
    public async Task Should_ReturnPermissionTree_When_ScannerProvidesDefinitions()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("get-permission-tree-scanner")
            .Options;
        await using var context = new AppDbContext(options);
        var handler = new GetPermissionTreeQueryHandler(
            context,
            new global::Insight.Application.Core.Services.ModulePermissionRegistry(
                new global::Insight.Application.Core.Services.ModulePermissionScanner()));

        var result = await handler.HandleAsync(new GetPermissionTreeQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        IReadOnlyList<PermissionTreeNode> tree = result.Value!;
        tree.Should().NotBeEmpty();
        tree.Should().Contain(item => item.ResourceType == PermissionResourceType.Menu);
        tree.SelectMany(item => item.Children)
            .Should()
            .Contain(item => item.ResourceType == PermissionResourceType.Api);
    }

    [Test]
    public async Task Should_ReturnPermissionTreeFromResources_When_ResourcesExist()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("get-permission-tree-resources")
            .Options;
        await using var context = new AppDbContext(options);
        PermissionResource moduleResource = new()
        {
            ResourceKey = "module:UserManagement",
            Name = "UserManagement",
            DisplayName = "UserManagement",
            ResourceType = (int)PermissionResourceType.Menu,
            Module = "UserManagement",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        };
        context.PermissionResources.Add(moduleResource);
        await context.SaveChangesAsync();
        context.PermissionResources.Add(new PermissionResource
        {
            ResourceKey = "permission:users.read",
            Name = "users.read",
            DisplayName = "读取用户",
            ResourceType = (int)PermissionResourceType.Api,
            Module = "UserManagement",
            PermissionName = "users.read",
            ParentId = moduleResource.Id,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new GetPermissionTreeQueryHandler(
            context,
            new global::Insight.Application.Core.Services.ModulePermissionRegistry(
                new global::Insight.Application.Core.Services.ModulePermissionScanner()));

        var result = await handler.HandleAsync(new GetPermissionTreeQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        IReadOnlyList<PermissionTreeNode> tree = result.Value!;
        tree.Should().ContainSingle(item => item.Id == "module:UserManagement");
        tree.Single().Children.Should().ContainSingle(item => item.Id == "permission:users.read");
    }

    [Test]
    public async Task Should_ReturnRolePermissionTreeWithSelectionState_When_RoleBindingsExist()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("get-role-permission-tree")
            .Options;
        await using var context = new AppDbContext(options);
        PermissionResource moduleResource = new()
        {
            ResourceKey = "module:UserManagement",
            Name = "UserManagement",
            DisplayName = "用户管理",
            ResourceType = (int)PermissionResourceType.Menu,
            Module = "UserManagement",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        };
        context.PermissionResources.Add(moduleResource);
        await context.SaveChangesAsync();
        PermissionResource readResource = new()
        {
            ResourceKey = "permission:users.read",
            Name = "users.read",
            DisplayName = "读取用户",
            ResourceType = (int)PermissionResourceType.Api,
            Module = "UserManagement",
            PermissionName = "users.read",
            ParentId = moduleResource.Id,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        };
        PermissionResource writeResource = new()
        {
            ResourceKey = "permission:users.write",
            Name = "users.write",
            DisplayName = "编辑用户",
            ResourceType = (int)PermissionResourceType.Api,
            Module = "UserManagement",
            PermissionName = "users.write",
            ParentId = moduleResource.Id,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        };
        context.PermissionResources.AddRange(readResource, writeResource);
        await context.SaveChangesAsync();
        context.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "operator",
            PermissionName = "users.read",
            ResourceId = readResource.Id,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new GetRolePermissionTreeQueryHandler(
            context,
            new global::Insight.Application.Core.Services.ModulePermissionRegistry(
                new global::Insight.Application.Core.Services.ModulePermissionScanner()));

        var result = await handler.HandleAsync(
            new GetRolePermissionTreeQuery { RoleName = "operator" },
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        RolePermissionTreeNode root = result.Value!.Single(item => item.Id == "module:UserManagement");
        root.Selected.Should().BeFalse();
        root.Indeterminate.Should().BeTrue();
        root.Children.Single(item => item.Id == "permission:users.read").Selected.Should().BeTrue();
        root.Children.Single(item => item.Id == "permission:users.write").Selected.Should().BeFalse();
    }
}


