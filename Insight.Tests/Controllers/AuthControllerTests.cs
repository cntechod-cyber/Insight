using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Modules.Auth.Events;
using Insight.Application.Modules.Auth.Models;
using Insight.Shared.Results.Models;
using Insight.Web.Modules.AuditManagement.Controllers.Api;
using Insight.Web.Modules.Auth.Requests;
using Insight.Web.Services.Notifications.Interfaces;

namespace Insight.Tests.Controllers;

[TestFixture]
public class AuthControllerTests
{
    [Test]
    public async Task Should_ReturnOk_When_LoginSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        commandBus.Setup(x => x.SendAsync<LoginUserCommand, LoginResult>(It.IsAny<LoginUserCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<LoginResult>.Success(new LoginResult("u-1", "token", DateTime.UtcNow, new[] { "admin" }, "v1")));
        var requestContextAccessor = new Mock<IRequestContextAccessor>();
        var notificationHub = new Mock<IUserSessionNotificationHub>();
        var controller = CreateController(commandBus, requestContextAccessor, notificationHub);
        controller.HttpContext.Request.Headers.UserAgent = "test-agent";
        controller.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse("127.0.0.1");

        var result = await controller.LoginAsync(new LoginRequest
        {
            UserId = "u-1",
            Password = "pwd",
            CaptchaToken = "c1",
            CaptchaCode = "c2"
        }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Test]
    public async Task Should_ReturnOk_For_AuthCommands()
    {
        var commandBus = new Mock<ICommandBus>();
        commandBus.Setup(x => x.SendAsync<RequestLoginChallengeCommand, LoginChallengeResult>(It.IsAny<RequestLoginChallengeCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<LoginChallengeResult>.Success(new LoginChallengeResult("u-2", "t1", "c1", DateTime.UtcNow)));
        commandBus.Setup(x => x.SendAsync<SsoLoginCommand, LoginResult>(It.IsAny<SsoLoginCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<LoginResult>.Success(new LoginResult("u-2", "token", DateTime.UtcNow, new[] { "ops" }, "v2")));
        commandBus.Setup(x => x.SendAsync<RequestPasswordResetCommand, PasswordResetTokenResult>(It.IsAny<RequestPasswordResetCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<PasswordResetTokenResult>.Success(new PasswordResetTokenResult("u-2", "reset", DateTime.UtcNow)));
        commandBus.Setup(x => x.SendAsync<ResetPasswordCommand, bool>(It.IsAny<ResetPasswordCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));
        commandBus.Setup(x => x.SendAsync<ForceLogoutUserCommand, bool>(It.IsAny<ForceLogoutUserCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));
        var requestContextAccessor = new Mock<IRequestContextAccessor>();
        var notificationHub = new Mock<IUserSessionNotificationHub>();
        var controller = CreateController(commandBus, requestContextAccessor, notificationHub);
        controller.HttpContext.Request.Headers.UserAgent = "sso-agent";

        var challengeResult = await controller.RequestLoginChallengeAsync(new LoginChallengeRequest { UserId = "u-2" }, CancellationToken.None);
        var ssoResult = await controller.SsoLoginAsync(new SsoLoginRequest { Token = "token" }, CancellationToken.None);
        var resetRequestResult = await controller.RequestResetAsync(new RequestPasswordResetRequest { UserId = "u-2" }, CancellationToken.None);
        var resetResult = await controller.ResetPasswordAsync(new ResetPasswordRequest { UserId = "u-2", Token = "reset", NewPassword = "newpwd" }, CancellationToken.None);
        var forceLogoutResult = await controller.ForceLogoutAsync("u-2", CancellationToken.None);

        challengeResult.Should().BeOfType<OkObjectResult>();
        ssoResult.Should().BeOfType<OkObjectResult>();
        resetRequestResult.Should().BeOfType<OkObjectResult>();
        resetResult.Should().BeOfType<OkObjectResult>();
        forceLogoutResult.Should().BeOfType<OkObjectResult>();
    }

    [Test]
    public async Task Should_UseHeaderToken_When_LogoutRequestTokenMissing()
    {
        var commandBus = new Mock<ICommandBus>();
        LogoutUserCommand? captured = null;
        commandBus.Setup(x => x.SendAsync<LogoutUserCommand, bool>(It.IsAny<LogoutUserCommand>(), It.IsAny<CancellationToken>()))
            .Callback<LogoutUserCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result<bool>.Success(true));
        var requestContextAccessor = new Mock<IRequestContextAccessor>();
        var notificationHub = new Mock<IUserSessionNotificationHub>();
        var controller = CreateController(commandBus, requestContextAccessor, notificationHub);
        controller.HttpContext.Request.Headers["X-Session-Token"] = "header-token";

        var result = await controller.LogoutAsync(new LogoutRequest { Token = string.Empty }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        captured.Should().NotBeNull();
        captured!.Token.Should().Be("header-token");
    }

    [Test]
    public async Task Should_SendUpdatePasswordCommand_WithUserId()
    {
        var commandBus = new Mock<ICommandBus>();
        UpdatePasswordCommand? captured = null;
        commandBus.Setup(x => x.SendAsync<UpdatePasswordCommand, bool>(It.IsAny<UpdatePasswordCommand>(), It.IsAny<CancellationToken>()))
            .Callback<UpdatePasswordCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result<bool>.Success(true));
        var requestContextAccessor = new Mock<IRequestContextAccessor>();
        requestContextAccessor.SetupGet(x => x.UserId).Returns("u-20");
        var notificationHub = new Mock<IUserSessionNotificationHub>();
        var controller = CreateController(commandBus, requestContextAccessor, notificationHub);

        var result = await controller.UpdatePasswordAsync(new UpdatePasswordRequest
        {
            CurrentPassword = "old",
            NewPassword = "new"
        }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        captured.Should().NotBeNull();
        captured!.UserId.Should().Be("u-20");
    }

    [Test]
    public async Task Should_ReturnUnauthorized_When_SessionStreamWithoutUser()
    {
        var commandBus = new Mock<ICommandBus>();
        var requestContextAccessor = new Mock<IRequestContextAccessor>();
        requestContextAccessor.SetupGet(x => x.UserId).Returns((string?)null);
        var notificationHub = new Mock<IUserSessionNotificationHub>();
        var controller = CreateController(commandBus, requestContextAccessor, notificationHub);

        await controller.GetSessionStreamAsync(CancellationToken.None);

        controller.HttpContext.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
    }

    [Test]
    public async Task Should_WriteSessionStream_When_NotificationReceived()
    {
        var commandBus = new Mock<ICommandBus>();
        var requestContextAccessor = new Mock<IRequestContextAccessor>();
        requestContextAccessor.SetupGet(x => x.UserId).Returns("u-30");
        var notificationHub = new Mock<IUserSessionNotificationHub>();
        notificationHub.Setup(x => x.SubscribeAsync("u-30", It.IsAny<CancellationToken>()))
            .Returns(CreateNotifications());
        var controller = CreateController(commandBus, requestContextAccessor, notificationHub);
        var responseStream = new MemoryStream();
        controller.HttpContext.Response.Body = responseStream;

        await controller.GetSessionStreamAsync(CancellationToken.None);

        controller.HttpContext.Response.ContentType.Should().Be("text/event-stream");
        responseStream.Position = 0;
        string payload = Encoding.UTF8.GetString(responseStream.ToArray());
        payload.Should().Contain("session_invalidated");
        payload.Should().Contain("u-30");
    }

    private static AuthController CreateController(Mock<ICommandBus> commandBus, Mock<IRequestContextAccessor> requestContextAccessor, Mock<IUserSessionNotificationHub> notificationHub)
    {
        return new AuthController(commandBus.Object, requestContextAccessor.Object, notificationHub.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-auth" }
            }
        };
    }

    private static async IAsyncEnumerable<UserSessionInvalidatedEvent> CreateNotifications()
    {
        yield return new UserSessionInvalidatedEvent("u-30", "v1", "logout", DateTime.UtcNow);
        await Task.CompletedTask;
    }
}


