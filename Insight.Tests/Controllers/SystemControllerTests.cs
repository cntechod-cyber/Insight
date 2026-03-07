using FluentAssertions;
using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Web.Controllers;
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
        commandBus.Setup(x => x.SendAsync<RecoverSystemCommand, SystemRecoverResult>(
                It.IsAny<RecoverSystemCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<SystemRecoverResult>.Success(
                new SystemRecoverResult("op-1", "done", DateTime.UtcNow)));

        var controller = new SystemController(commandBus.Object)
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
            IdempotencyKey = "idp-1",
            HardwareFingerprint = "hw-001"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system");
    }
}
