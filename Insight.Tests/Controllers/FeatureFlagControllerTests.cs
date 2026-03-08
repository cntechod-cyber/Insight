using FluentAssertions;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Shared.Results.Models;
using Insight.Web.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Controllers;

[TestFixture]
public class FeatureFlagControllerTests
{
    [Test]
    public async Task Should_ReturnOkApiResponse_When_FlagQueried()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetFeatureFlagQuery, FeatureFlagValue>(
                It.IsAny<GetFeatureFlagQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FeatureFlagValue("StrictHardwareGuard", true, DateTime.UtcNow));

        var controller = new FeatureFlagController(queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-flag" }
            }
        };

        var result = await controller.GetAsync("StrictHardwareGuard", CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-flag");
    }
}
