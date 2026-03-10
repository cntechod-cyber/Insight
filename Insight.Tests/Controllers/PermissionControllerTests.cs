using FluentAssertions;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Shared.Results.Models;
using Insight.Web.Controllers;
using Insight.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Controllers;

/// <summary>
/// 权限管理控制器测试。
/// </summary>
[TestFixture]
public class PermissionControllerTests
{
    /// <summary>
    /// 测试授予角色权限成功时返回成功响应。
    /// </summary>
    [Test]
    public async Task Should_ReturnOkApiResponse_When_GrantSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<GrantRolePermissionCommand, RolePermissionSummary>(
                It.IsAny<GrantRolePermissionCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<RolePermissionSummary>.Success(
                new RolePermissionSummary("admin", new[] { "users.read" }, DateTime.UtcNow)));
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-grant" }
            }
        };

        var result = await controller.GrantAsync(new GrantRolePermissionRequest
        {
            RoleName = "admin",
            PermissionName = "users.read"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-perm-grant");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_RevokeSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<RevokeRolePermissionCommand, RolePermissionSummary>(
                It.IsAny<RevokeRolePermissionCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<RolePermissionSummary>.Success(
                new RolePermissionSummary("admin", Array.Empty<string>(), DateTime.UtcNow)));
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-revoke" }
            }
        };

        var result = await controller.RevokeAsync(new RevokeRolePermissionRequest
        {
            RoleName = "admin",
            PermissionName = "users.read"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-perm-revoke");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_UpsertResourceSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<UpsertPermissionResourceCommand, PermissionResourceSummary>(
                It.IsAny<UpsertPermissionResourceCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<PermissionResourceSummary>.Success(
                new PermissionResourceSummary(
                    "button:users.export",
                    "users.export",
                    "导出",
                    PermissionResourceType.Button,
                    "UserManagement",
                    "users.export",
                    "menu:users",
                    DateTime.UtcNow)));
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-resource" }
            }
        };

        var result = await controller.UpsertResourceAsync(new UpsertPermissionResourceRequest
        {
            ResourceKey = "button:users.export",
            Name = "users.export",
            DisplayName = "导出",
            ResourceType = PermissionResourceType.Button,
            Module = "UserManagement",
            PermissionName = "users.export",
            ParentResourceKey = "menu:users"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-perm-resource");
    }

    /// <summary>
    /// 测试批量授予角色权限成功时返回成功响应。
    /// </summary>
    [Test]
    public async Task Should_ReturnOkApiResponse_When_BatchGrantSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<BatchGrantRolePermissionsCommand, RolePermissionSummary>(
                It.IsAny<BatchGrantRolePermissionsCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<RolePermissionSummary>.Success(
                new RolePermissionSummary("admin", new[] { "users.read", "roles.read" }, DateTime.UtcNow)));
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-batch" }
            }
        };

        var result = await controller.BatchGrantAsync("admin", new BatchGrantRolePermissionsRequest
        {
            PermissionNames = new[] { "users.read", "roles.read" }
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-perm-batch");
    }

    [Test]
    public async Task Should_PassBatchGrantProtocolFields_When_BatchGrantInvoked()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        BatchGrantRolePermissionsCommand? capturedCommand = null;
        commandBus.Setup(x => x.SendAsync<BatchGrantRolePermissionsCommand, RolePermissionSummary>(
                It.IsAny<BatchGrantRolePermissionsCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback<BatchGrantRolePermissionsCommand, CancellationToken>((command, _) => capturedCommand = command)
            .ReturnsAsync(Result<RolePermissionSummary>.Success(
                new RolePermissionSummary("admin", new[] { "users.read" }, DateTime.UtcNow)));
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-batch-protocol" }
            }
        };

        await controller.BatchGrantAsync("admin", new BatchGrantRolePermissionsRequest
        {
            PermissionNames = new[] { "users.read" },
            ResourceKeys = new[] { "module:UserManagement" },
            Mode = "remove",
            InverseSelection = true
        }, CancellationToken.None);

        capturedCommand.Should().NotBeNull();
        capturedCommand!.RoleName.Should().Be("admin");
        capturedCommand.PermissionNames.Should().BeEquivalentTo("users.read");
        capturedCommand.ResourceKeys.Should().BeEquivalentTo("module:UserManagement");
        capturedCommand.Mode.Should().Be(PermissionGrantMode.Remove);
        capturedCommand.InverseSelection.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_RefreshSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<RefreshUserPermissionsCommand, UserEffectivePermissionSummary>(
                It.IsAny<RefreshUserPermissionsCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<UserEffectivePermissionSummary>.Success(
                new UserEffectivePermissionSummary(
                    "u-1",
                    new[] { "admin" },
                    new[] { "users.read", "roles.read" },
                    DateTime.UtcNow)));
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-refresh" }
            }
        };

        var result = await controller.RefreshAsync(new RefreshUserPermissionsRequest
        {
            UserId = "u-1"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-perm-refresh");
    }

    /// <summary>
    /// 测试查询权限目录成功时返回成功响应。
    /// </summary>
    [Test]
    public async Task Should_ReturnOkApiResponse_When_CatalogQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetPermissionCatalogQuery, IReadOnlyList<PermissionDefinition>>(
                It.IsAny<GetPermissionCatalogQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new PermissionDefinition("users.read", "读取用户信息", "UserManagement")
            });
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-catalog" }
            }
        };

        var result = await controller.GetCatalogAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-perm-catalog");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_PermissionTreeQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetPermissionTreeQuery, IReadOnlyList<PermissionTreeNode>>(
                It.IsAny<GetPermissionTreeQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new PermissionTreeNode(
                    "module:PermissionManagement",
                    "PermissionManagement",
                    "PermissionManagement",
                    PermissionResourceType.Menu,
                    new[]
                    {
                        new PermissionTreeNode(
                            "permission:permissions.read",
                            "permissions.read",
                            "读取权限配置",
                            PermissionResourceType.Api,
                            Array.Empty<PermissionTreeNode>())
                    })
            });
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-tree" }
            }
        };

        var result = await controller.GetTreeAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-perm-tree");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_RolePermissionsQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetRolePermissionsQuery, RolePermissionSummary>(
                It.IsAny<GetRolePermissionsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RolePermissionSummary(
                "operator",
                new[] { "users.read", "licenses.read" },
                DateTime.UtcNow));
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-role-permissions" }
            }
        };

        var result = await controller.GetRolePermissionsAsync("operator", CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-role-permissions");
    }

    [Test]
    public async Task Should_ReturnNotFound_When_UserEffectivePermissionsMissing()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserEffectivePermissionsQuery, UserEffectivePermissionSummary>(
                It.IsAny<GetUserEffectivePermissionsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEffectivePermissionSummary?)null);
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-effective-404" }
            }
        };

        var result = await controller.GetUserEffectivePermissionsAsync("u-none", CancellationToken.None);

        var notFound = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        var response = notFound.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.TraceId.Should().Be("trace-user-effective-404");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_UserEffectivePermissionsQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserEffectivePermissionsQuery, UserEffectivePermissionSummary>(
                It.IsAny<GetUserEffectivePermissionsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserEffectivePermissionSummary(
                "u-1",
                new[] { "admin" },
                new[] { "users.read", "roles.read" },
                DateTime.UtcNow));
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-effective-ok" }
            }
        };

        var result = await controller.GetUserEffectivePermissionsAsync("u-1", CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-user-effective-ok");
    }
}
