using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Shared.Results.Models;
using Insight.Web.Modules.AuditManagement.Controllers.Api;
using Insight.Web.Modules.Auth.Requests;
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
    public async Task Should_ReturnBadRequest_When_BatchGrantRequestBodyMissing()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-batch-null-body" }
            }
        };

        var result = await controller.BatchGrantAsync("admin", null, CancellationToken.None);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var response = badRequest.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.TraceId.Should().Be("trace-perm-batch-null-body");
        response.Error.Should().NotBeNull();
        response.Error!.Code.Should().Be("REQUEST_BODY_REQUIRED");
    }

    [Test]
    public async Task Should_DefaultToReplaceMode_When_BatchGrantModeEmpty()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        BatchGrantRolePermissionsCommand? capturedCommand = null;
        commandBus.Setup(x => x.SendAsync<BatchGrantRolePermissionsCommand, RolePermissionSummary>(
                It.IsAny<BatchGrantRolePermissionsCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback<BatchGrantRolePermissionsCommand, CancellationToken>((command, _) => capturedCommand = command)
            .ReturnsAsync(Result<RolePermissionSummary>.Success(
                new RolePermissionSummary("admin", Array.Empty<string>(), DateTime.UtcNow)));
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-batch-empty-mode" }
            }
        };

        await controller.BatchGrantAsync("admin", new BatchGrantRolePermissionsRequest
        {
            Mode = "   "
        }, CancellationToken.None);

        capturedCommand.Should().NotBeNull();
        capturedCommand!.Mode.Should().Be(PermissionGrantMode.Replace);
    }

    [Test]
    public async Task Should_ReturnBadRequestWithModeNotSupportedCode_When_BatchGrantModeInvalid()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        BatchGrantRolePermissionsCommand? capturedCommand = null;
        commandBus.Setup(x => x.SendAsync<BatchGrantRolePermissionsCommand, RolePermissionSummary>(
                It.IsAny<BatchGrantRolePermissionsCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback<BatchGrantRolePermissionsCommand, CancellationToken>((command, _) => capturedCommand = command)
            .ReturnsAsync(Result<RolePermissionSummary>.Fail("分配模式不支持。", "MODE_NOT_SUPPORTED"));
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-batch-invalid-mode" }
            }
        };

        var result = await controller.BatchGrantAsync("admin", new BatchGrantRolePermissionsRequest
        {
            Mode = "unsupported"
        }, CancellationToken.None);

        capturedCommand.Should().NotBeNull();
        capturedCommand!.Mode.Should().Be((PermissionGrantMode)0);
        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(400);
        var response = objectResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.TraceId.Should().Be("trace-perm-batch-invalid-mode");
        response.Error.Should().NotBeNull();
        response.Error!.Code.Should().Be("MODE_NOT_SUPPORTED");
    }

    [Test]
    public async Task Should_ReturnBadRequestWithResourceScopeEmptyCode_When_BatchGrantFailed()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<BatchGrantRolePermissionsCommand, RolePermissionSummary>(
                It.IsAny<BatchGrantRolePermissionsCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<RolePermissionSummary>.Fail("资源范围内未找到可分配权限。", "RESOURCE_SCOPE_EMPTY"));
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-batch-resource-empty" }
            }
        };

        var result = await controller.BatchGrantAsync("admin", new BatchGrantRolePermissionsRequest
        {
            ResourceKeys = new[] { "module:EmptyModule" }
        }, CancellationToken.None);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(400);
        var response = objectResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.TraceId.Should().Be("trace-perm-batch-resource-empty");
        response.Error.Should().NotBeNull();
        response.Error!.Code.Should().Be("RESOURCE_SCOPE_EMPTY");
    }

    [Test]
    public async Task Should_ReturnBadRequestWithPermissionNotFoundCode_When_BatchGrantFailed()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<BatchGrantRolePermissionsCommand, RolePermissionSummary>(
                It.IsAny<BatchGrantRolePermissionsCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<RolePermissionSummary>.Fail("权限不存在。", "PERMISSION_NOT_FOUND"));
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-perm-batch-permission-missing" }
            }
        };

        var result = await controller.BatchGrantAsync("admin", new BatchGrantRolePermissionsRequest
        {
            PermissionNames = new[] { "perm.unknown" }
        }, CancellationToken.None);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(400);
        var response = objectResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.TraceId.Should().Be("trace-perm-batch-permission-missing");
        response.Error.Should().NotBeNull();
        response.Error!.Code.Should().Be("PERMISSION_NOT_FOUND");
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
                new[] { "users.read", "roles.read" },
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
    public async Task Should_ReturnOkApiResponse_When_RolePermissionTreeQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetRolePermissionTreeQuery, IReadOnlyList<RolePermissionTreeNode>>(
                It.IsAny<GetRolePermissionTreeQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RolePermissionTreeNode(
                    "module:PermissionManagement",
                    "PermissionManagement",
                    "PermissionManagement",
                    PermissionResourceType.Menu,
                    false,
                    true,
                    new[]
                    {
                        new RolePermissionTreeNode(
                            "permission:permissions.read",
                            "permissions.read",
                            "读取权限配置",
                            PermissionResourceType.Api,
                            true,
                            false,
                            Array.Empty<RolePermissionTreeNode>())
                    })
            });
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-role-permission-tree" }
            }
        };

        var result = await controller.GetRolePermissionTreeAsync("operator", CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-role-permission-tree");
    }

    [Test]
    public async Task Should_KeepTreeSelectionConsistent_When_TreeBatchGrantTreeReplayed()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        HashSet<string> selectedPermissions = new(StringComparer.OrdinalIgnoreCase);
        string[] modulePermissions = ["users.read", "users.update"];
        queryBus.Setup(x => x.SendAsync<GetRolePermissionTreeQuery, IReadOnlyList<RolePermissionTreeNode>>(
                It.IsAny<GetRolePermissionTreeQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                bool readSelected = selectedPermissions.Contains("users.read");
                bool updateSelected = selectedPermissions.Contains("users.update");
                bool anySelected = readSelected || updateSelected;
                bool allSelected = readSelected && updateSelected;
                return new[]
                {
                    new RolePermissionTreeNode(
                        "module:UserManagement",
                        "UserManagement",
                        "UserManagement",
                        PermissionResourceType.Menu,
                        allSelected,
                        anySelected && !allSelected,
                        new[]
                        {
                            new RolePermissionTreeNode(
                                "permission:users.read",
                                "users.read",
                                "读取用户",
                                PermissionResourceType.Api,
                                readSelected,
                                false,
                                Array.Empty<RolePermissionTreeNode>()),
                            new RolePermissionTreeNode(
                                "permission:users.update",
                                "users.update",
                                "更新用户",
                                PermissionResourceType.Api,
                                updateSelected,
                                false,
                                Array.Empty<RolePermissionTreeNode>())
                        })
                };
            });
        commandBus.Setup(x => x.SendAsync<BatchGrantRolePermissionsCommand, RolePermissionSummary>(
                It.IsAny<BatchGrantRolePermissionsCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((BatchGrantRolePermissionsCommand command, CancellationToken _) =>
            {
                HashSet<string> normalizedPermissions = new(StringComparer.OrdinalIgnoreCase);
                if (command.PermissionNames != null)
                {
                    foreach (string permission in command.PermissionNames.Where(item => !string.IsNullOrWhiteSpace(item)))
                    {
                        normalizedPermissions.Add(permission.Trim());
                    }
                }

                HashSet<string> resourcePermissions = new(StringComparer.OrdinalIgnoreCase);
                if (command.ResourceKeys != null && command.ResourceKeys.Count > 0)
                {
                    foreach (string permission in modulePermissions)
                    {
                        resourcePermissions.Add(permission);
                    }
                }

                HashSet<string> incomingPermissions = new(normalizedPermissions, StringComparer.OrdinalIgnoreCase);
                foreach (string permission in resourcePermissions)
                {
                    incomingPermissions.Add(permission);
                }

                if (command.InverseSelection)
                {
                    incomingPermissions = new HashSet<string>(
                        resourcePermissions.Where(permission => !normalizedPermissions.Contains(permission)),
                        StringComparer.OrdinalIgnoreCase);
                }

                if (command.Mode == PermissionGrantMode.Replace)
                {
                    selectedPermissions.Clear();
                    foreach (string permission in incomingPermissions)
                    {
                        selectedPermissions.Add(permission);
                    }
                }
                else if (command.Mode == PermissionGrantMode.Add)
                {
                    foreach (string permission in incomingPermissions)
                    {
                        selectedPermissions.Add(permission);
                    }
                }
                else if (command.Mode == PermissionGrantMode.Remove)
                {
                    foreach (string permission in incomingPermissions)
                    {
                        selectedPermissions.Remove(permission);
                    }
                }

                return Result<RolePermissionSummary>.Success(
                    new RolePermissionSummary(
                        command.RoleName,
                        selectedPermissions.ToArray(),
                        DateTime.UtcNow));
            });
        var controller = new PermissionController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-tree-batch-tree-consistency" }
            }
        };

        var treeBeforeResult = await controller.GetRolePermissionTreeAsync("admin", CancellationToken.None);
        var treeBeforeResponse = treeBeforeResult.Should().BeOfType<OkObjectResult>().Subject.Value.Should().BeOfType<ApiResponse>().Subject;
        var treeBefore = treeBeforeResponse.Data.Should().BeAssignableTo<IReadOnlyList<RolePermissionTreeNode>>().Subject;
        treeBefore.Single().Selected.Should().BeFalse();
        treeBefore.Single().Indeterminate.Should().BeFalse();

        await controller.BatchGrantAsync("admin", new BatchGrantRolePermissionsRequest
        {
            ResourceKeys = new[] { "module:UserManagement" },
            Mode = "add"
        }, CancellationToken.None);

        var treeAfterSelectAllResult = await controller.GetRolePermissionTreeAsync("admin", CancellationToken.None);
        var treeAfterSelectAllResponse = treeAfterSelectAllResult.Should().BeOfType<OkObjectResult>().Subject.Value.Should().BeOfType<ApiResponse>().Subject;
        var treeAfterSelectAll = treeAfterSelectAllResponse.Data.Should().BeAssignableTo<IReadOnlyList<RolePermissionTreeNode>>().Subject;
        treeAfterSelectAll.Single().Selected.Should().BeTrue();
        treeAfterSelectAll.Single().Indeterminate.Should().BeFalse();

        await controller.BatchGrantAsync("admin", new BatchGrantRolePermissionsRequest
        {
            ResourceKeys = new[] { "module:UserManagement" },
            PermissionNames = new[] { "users.read" },
            InverseSelection = true,
            Mode = "replace"
        }, CancellationToken.None);

        var treeAfterInverseResult = await controller.GetRolePermissionTreeAsync("admin", CancellationToken.None);
        var treeAfterInverseResponse = treeAfterInverseResult.Should().BeOfType<OkObjectResult>().Subject.Value.Should().BeOfType<ApiResponse>().Subject;
        var treeAfterInverse = treeAfterInverseResponse.Data.Should().BeAssignableTo<IReadOnlyList<RolePermissionTreeNode>>().Subject;
        treeAfterInverse.Single().Selected.Should().BeFalse();
        treeAfterInverse.Single().Indeterminate.Should().BeTrue();
        treeAfterInverse.Single().Children.Should().ContainSingle(item => item.Name == "users.read" && !item.Selected);
        treeAfterInverse.Single().Children.Should().ContainSingle(item => item.Name == "users.update" && item.Selected);

        await controller.BatchGrantAsync("admin", new BatchGrantRolePermissionsRequest
        {
            ResourceKeys = new[] { "module:UserManagement" },
            Mode = "remove"
        }, CancellationToken.None);

        var treeAfterUncheckResult = await controller.GetRolePermissionTreeAsync("admin", CancellationToken.None);
        var treeAfterUncheckResponse = treeAfterUncheckResult.Should().BeOfType<OkObjectResult>().Subject.Value.Should().BeOfType<ApiResponse>().Subject;
        var treeAfterUncheck = treeAfterUncheckResponse.Data.Should().BeAssignableTo<IReadOnlyList<RolePermissionTreeNode>>().Subject;
        treeAfterUncheck.Single().Selected.Should().BeFalse();
        treeAfterUncheck.Single().Indeterminate.Should().BeFalse();
        treeAfterUncheck.Single().Children.Should().OnlyContain(item => !item.Selected);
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


