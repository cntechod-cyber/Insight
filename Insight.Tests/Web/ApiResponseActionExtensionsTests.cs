using FluentAssertions;
using Insight.Shared.Results.Models;
using Insight.Web.Modules.AuditManagement.Controllers.Pages;
using Insight.Web.Core.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class ApiResponseActionExtensionsTests
{
    [Test]
    public void Should_ReturnOkResult_When_OkApiResponseCalled()
    {
        HomeController controller = CreateController("trace-ok");

        IActionResult result = controller.OkApiResponse(new { Name = "demo" });

        OkObjectResult ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ApiResponse response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-ok");
    }

    [Test]
    public void Should_ReturnBadRequestResult_When_BadRequestApiResponseCalled()
    {
        HomeController controller = CreateController("trace-bad");

        IActionResult result = controller.BadRequestApiResponse("bad request", "E_BAD");

        BadRequestObjectResult bad = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        ApiResponse response = bad.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("E_BAD");
        response.TraceId.Should().Be("trace-bad");
    }

    [Test]
    public void Should_ReturnNotFoundResult_When_NotFoundApiResponseCalled()
    {
        HomeController controller = CreateController("trace-notfound");

        IActionResult result = controller.NotFoundApiResponse("not found", "NOT_FOUND");

        NotFoundObjectResult notFound = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        ApiResponse response = notFound.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("NOT_FOUND");
        response.TraceId.Should().Be("trace-notfound");
    }

    [Test]
    public void Should_ReturnOkResult_When_CommandResultIsSuccess()
    {
        HomeController controller = CreateController("trace-command-ok");

        object result = Result<string>.Success("done");
        IActionResult actionResult = controller.ToCommandActionResult<string>(result, "default fail");

        OkObjectResult ok = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        ApiResponse response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-command-ok");
    }

    [Test]
    public void Should_ReturnMappedStatusResult_When_CommandResultIsFailed()
    {
        HomeController controller = CreateController("trace-command-bad");

        object result = Result<string>.Fail("failed", "NOT_FOUND");
        IActionResult actionResult = controller.ToCommandActionResult<string>(result, "default fail");

        ObjectResult objectResult = actionResult.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(404);
        ApiResponse response = objectResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("NOT_FOUND");
        response.Message.Should().Be("failed");
        response.TraceId.Should().Be("trace-command-bad");
    }

    private static HomeController CreateController(string traceId)
    {
        HomeController controller = new()
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    TraceIdentifier = traceId
                }
            }
        };
        return controller;
    }
}


