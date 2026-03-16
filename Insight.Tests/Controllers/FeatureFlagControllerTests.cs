using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Core.Messaging.Queries;
using Insight.Shared.Results.Models;
using Insight.Web.Modules.AuditManagement.Controllers.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Controllers;

[TestFixture]
public class FeatureFlagControllerTests
{
    [Test]
    public async Task Should_ReturnNotFound_When_FlagMissing()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetFeatureFlagQuery, FeatureFlagValue>(
                It.IsAny<GetFeatureFlagQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlagValue?)null);
        var controller = new FeatureFlagController(queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-flag-404" }
            }
        };

        var result = await controller.GetAsync("flag-missing", CancellationToken.None);

        var notFound = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        var response = notFound.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.TraceId.Should().Be("trace-flag-404");
    }

    [Test]
    public async Task Should_ReturnOk_When_FlagFound()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetFeatureFlagQuery, FeatureFlagValue>(
                It.IsAny<GetFeatureFlagQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FeatureFlagValue("flag-a", true, DateTime.UtcNow));
        var controller = new FeatureFlagController(queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-flag-ok" }
            }
        };

        var result = await controller.GetAsync("flag-a", CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-flag-ok");
    }
}


