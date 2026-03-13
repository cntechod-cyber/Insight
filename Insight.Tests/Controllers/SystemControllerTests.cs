using FluentAssertions;
using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Models.Enums;
using Insight.Shared.Results.Models;
using Insight.Web.Controllers.Api;
using Insight.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Controllers;

[TestFixture]
public class SystemControllerTests
{
    [Test]
    public async Task Should_ReturnOkApiResponse_When_RecoverSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<RecoverSystemCommand, SystemRecoverResult>(
                It.IsAny<RecoverSystemCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<SystemRecoverResult>.Success(
                new SystemRecoverResult("op-1", "done", DateTime.UtcNow)));

        var controller = new SystemController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-system" }
            }
        };

        var result = await controller.RecoverAsync(new RecoverSystemRequest
        {
            AdminKey = "admin-key-001",
            RecoveryToken = "INSIGHT-RECOVER-KEY",
            IdempotencyKey = "idp-1"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_SystemStatusQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetSystemStatusQuery, SystemStatusSummary>(
                It.IsAny<GetSystemStatusQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemStatusSummary(1, 2, 3, 4, DateTime.UtcNow));

        var controller = new SystemController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-system-status" }
            }
        };

        var result = await controller.GetStatusAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-status");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_ProtectionModeQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetSystemProtectionStateQuery, SystemProtectionStateSnapshot>(
                It.IsAny<GetSystemProtectionStateQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionStateSnapshot(
                SystemProtectionMode.ReadOnlyDegraded,
                "watchdog heartbeat missing",
                DateTime.UtcNow));

        var controller = new SystemController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-system-protection" }
            }
        };

        var result = await controller.GetProtectionModeAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-protection");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_EmergencyLockRequested()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<SetSystemProtectionModeCommand, SystemProtectionModeResult>(
                It.IsAny<SetSystemProtectionModeCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<SystemProtectionModeResult>.Success(
                new SystemProtectionModeResult(
                    SystemProtectionMode.EmergencyLocked,
                    "intrusion detected",
                    DateTime.UtcNow,
                    "admin")));

        var controller = new SystemController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-system-lock" }
            }
        };

        var result = await controller.EmergencyLockAsync(new SystemProtectionModeRequest
        {
            Reason = "intrusion detected",
            ChangedBy = "admin"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-lock");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_ProtectionHistoryQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        IReadOnlyCollection<SystemProtectionHistoryEntry> history = new[]
        {
            new SystemProtectionHistoryEntry(SystemProtectionMode.ReadOnlyDegraded, "watchdog heartbeat missing", "watchdog", DateTime.UtcNow)
        };
        queryBus.Setup(x => x.SendAsync<GetSystemProtectionHistoryQuery, IReadOnlyCollection<SystemProtectionHistoryEntry>>(
                It.IsAny<GetSystemProtectionHistoryQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(history);

        var controller = new SystemController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-system-history" }
            }
        };

        var result = await controller.GetProtectionHistoryAsync(20, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-history");
    }
}
