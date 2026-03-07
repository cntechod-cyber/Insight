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
public class LicenseControllerTests
{
    [Test]
    public async Task Should_ReturnOkApiResponse_When_ActivateSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        commandBus.Setup(x => x.SendAsync<ActivateLicenseCommand, LicenseActivationResult>(
                It.IsAny<ActivateLicenseCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<LicenseActivationResult>.Success(
                new LicenseActivationResult(1, "LIC-001", "Active", DateTime.UtcNow)));

        var controller = new LicenseController(commandBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-license" }
            }
        };

        var result = await controller.ActivateAsync(new ActivateLicenseRequest
        {
            LicenseKey = "LIC-001",
            HardwareFingerprint = "hw-001",
            IdempotencyKey = "idp-lic-1"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-license");
    }
}
