using FluentAssertions;
using Insight.Application.Interfaces;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Models;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Shared.Results.Models;
using Insight.Web.Controllers;
using Insight.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Controllers;

[TestFixture]
public class UserControllerTests
{
    [Test]
    public async Task Should_ReturnOkApiResponse_When_CreateUserSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<CreateUserCommand, UserSummary>(
                It.IsAny<CreateUserCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<UserSummary>.Success(
                new UserSummary("u-001", "测试用户", "u001@test.local", "Active", new[] { "admin" }, DateTime.UtcNow)));

        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-create" }
            }
        };

        var result = await controller.CreateAsync(new CreateUserRequest
        {
            UserId = "u-001",
            DisplayName = "测试用户",
            Email = "u001@test.local",
            Roles = new[] { "admin" }
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-user-create");
    }

    [Test]
    public async Task Should_ReturnNotFound_When_UserDoesNotExist()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserByUserIdQuery, UserSummary>(
                It.IsAny<GetUserByUserIdQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserSummary?)null);

        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-get" }
            }
        };

        var result = await controller.GetByUserIdAsync("u-none", CancellationToken.None);

        var notFoundResult = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        var response = notFoundResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.TraceId.Should().Be("trace-user-get");
    }

    [Test]
    public async Task Should_ReturnOk_When_UserExists()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserByUserIdQuery, UserSummary>(
                It.IsAny<GetUserByUserIdQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserSummary("u-100", "用户", "u100@test.local", "Active", new[] { "user" }, DateTime.UtcNow));

        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-ok" }
            }
        };

        var result = await controller.GetByUserIdAsync("u-100", CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-user-ok");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_UserListQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
                It.IsAny<GetUserListQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new UserSummary("u-200", "列表用户", "u200@test.local", "Active", new[] { "user" }, DateTime.UtcNow)
            });

        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-list" }
            }
        };

        var result = await controller.GetListAsync(true, null, null, CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-user-list");
    }
}
