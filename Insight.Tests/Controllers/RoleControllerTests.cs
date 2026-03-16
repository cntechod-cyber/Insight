using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Application.Modules.RoleManagement.Models;
using Insight.Application.Modules.RoleManagement.Queries;
using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Results.Models;
using Insight.Web.Modules.AuditManagement.Controllers.Api;
using Insight.Web.Modules.Auth.Requests;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Controllers;

[TestFixture]
public class RoleControllerTests
{
    [Test]
    public async Task Should_ReturnOkApiResponse_When_RoleListQueriedWithPaging()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        IPaginatedResult<RoleSummary> paged = new PaginatedResult<RoleSummary>(
            new[]
            {
                new RoleSummary("admin", "Active", "Department", "管理员", DateTime.UtcNow)
            },
            0,
            20,
            1);
        queryBus.Setup(x => x.SendAsync<GetRoleListQuery, IPaginatedResult<RoleSummary>>(
                It.IsAny<GetRoleListQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(paged);
        var controller = new RoleController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-role-list" }
            }
        };

        var result = await controller.GetListAsync(
            true,
            "admin",
            "Active",
            null,
            null,
            null,
            1,
            20,
            "管理员",
            CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-role-list");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_RoleUsersQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        IPaginatedResult<RoleUserSummary> paged = new PaginatedResult<RoleUserSummary>(
            new[]
            {
                new RoleUserSummary("u-1", "用户1", "u1@test.local", "Active", new[] { "admin" }, DateTime.UtcNow)
            },
            0,
            20,
            1);
        queryBus.Setup(x => x.SendAsync<GetRoleUsersQuery, IPaginatedResult<RoleUserSummary>>(
                It.IsAny<GetRoleUsersQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(paged);
        var controller = new RoleController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-role-users" }
            }
        };

        var result = await controller.GetRoleUsersAsync("admin", 1, 20, CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-role-users");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_RoleCopied()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<CopyRoleCommand, RoleSummary>(
                It.IsAny<CopyRoleCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<RoleSummary>.Success(
                new RoleSummary("admin-copy", "Active", "Department", "复制角色", DateTime.UtcNow)));
        var controller = new RoleController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-role-copy" }
            }
        };

        var result = await controller.CopyAsync("admin", new CopyRoleRequest
        {
            NewRoleName = "admin-copy",
            Description = "复制角色"
        }, CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-role-copy");
    }
}


