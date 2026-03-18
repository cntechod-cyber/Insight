using FluentAssertions;
using Insight.Application.Modules.FeatureFlags.Commands;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Shared.Results.Models;
using Insight.Web.Modules.FeatureFlags.Requests;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Controllers;

[TestFixture]
public class FeatureFlagControllerTests
{
    [Test]
    public async Task Should_ReturnOk_When_QueryingFlagList()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetFeatureFlagsQuery, IReadOnlyList<FeatureFlagValue>>(
                It.IsAny<GetFeatureFlagsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new FeatureFlagValue("flag-a", true, DateTime.UtcNow),
                new FeatureFlagValue("flag-b", false, DateTime.UtcNow)
            ]);
        var controller = new FeatureFlagController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-flag-list" }
            }
        };

        var result = await controller.GetListAsync(CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-flag-list");
    }

    [Test]
    public async Task Should_ReturnNotFound_When_FlagMissing()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetFeatureFlagQuery, FeatureFlagValue>(
                It.IsAny<GetFeatureFlagQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlagValue?)null);
        var controller = new FeatureFlagController(commandBus.Object, queryBus.Object)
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
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetFeatureFlagQuery, FeatureFlagValue>(
                It.IsAny<GetFeatureFlagQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FeatureFlagValue("flag-a", true, DateTime.UtcNow));
        var controller = new FeatureFlagController(commandBus.Object, queryBus.Object)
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

    [Test]
    public async Task Should_CreateFeatureFlag_When_CommandSucceeds()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<CreateFeatureFlagCommand, FeatureFlagValue>(
                It.IsAny<CreateFeatureFlagCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<FeatureFlagValue>.Success(new FeatureFlagValue("flag-new", true, DateTime.UtcNow)));
        var controller = new FeatureFlagController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-flag-create" }
            }
        };

        var result = await controller.CreateAsync(
            new CreateFeatureFlagRequest { FlagName = "flag-new", Enabled = true },
            CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-flag-create");
    }

    [Test]
    public async Task Should_UpdateFeatureFlag_When_CommandSucceeds()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<UpdateFeatureFlagCommand, FeatureFlagValue>(
                It.IsAny<UpdateFeatureFlagCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<FeatureFlagValue>.Success(new FeatureFlagValue("flag-update", false, DateTime.UtcNow)));
        var controller = new FeatureFlagController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-flag-update" }
            }
        };

        var result = await controller.UpdateAsync(
            "flag-update",
            new UpdateFeatureFlagRequest { Enabled = false },
            CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-flag-update");
    }

    [Test]
    public async Task Should_ReturnBadRequest_When_DeleteFeatureFlagFailed()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<DeleteFeatureFlagCommand, bool>(
                It.IsAny<DeleteFeatureFlagCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Fail("delete failed", "FEATURE_FLAG_NOT_FOUND"));
        var controller = new FeatureFlagController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-flag-delete" }
            }
        };

        var result = await controller.DeleteAsync("flag-missing", CancellationToken.None);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(400);
        var response = objectResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("FEATURE_FLAG_NOT_FOUND");
        response.TraceId.Should().Be("trace-flag-delete");
    }
}
