using FluentAssertions;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Handlers;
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

        var result = await handler.HandleAsync(new GetRolePermissionsQuery { RoleName = "operator" }, CancellationToken.None);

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
            new global::Insight.Application.Services.ModulePermissionRegistry(new global::Insight.Application.Services.ModulePermissionScanner()));

        var result = await handler.HandleAsync(new GetPermissionCatalogQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Should().Contain(item => item.Name == "users.read");
        result.Value.Should().Contain(item => item.Name == "permissions.grant");
    }
}
