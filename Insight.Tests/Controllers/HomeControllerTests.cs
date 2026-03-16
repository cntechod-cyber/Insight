using FluentAssertions;
using Insight.Web.Modules.AuditManagement.Controllers.Pages;
using Insight.Web.Modules.Auth.Requests;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;
using System.Diagnostics;

namespace Insight.Tests.Controllers;

[TestFixture]
public class HomeControllerTests
{
    [Test]
    public void Should_ReturnViewResult_When_IndexCalled()
    {
        var controller = new HomeController();

        var result = controller.Index();

        result.Should().BeOfType<ViewResult>();
    }

    [Test]
    public void Should_ReturnViewResult_When_PrivacyCalled()
    {
        var controller = new HomeController();

        var result = controller.Privacy();

        result.Should().BeOfType<ViewResult>();
    }

    [Test]
    public void Should_UseActivityId_When_ErrorCalledWithCurrentActivity()
    {
        var controller = new HomeController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-http" }
            }
        };
        using var activity = new Activity("test");
        activity.Start();

        var result = controller.Error();

        var viewResult = result.Should().BeOfType<ViewResult>().Subject;
        var model = viewResult.Model.Should().BeOfType<ErrorViewModel>().Subject;
        model.RequestId.Should().Be(activity.Id);
    }

    [Test]
    public void Should_UseHttpTraceId_When_ErrorCalledWithoutCurrentActivity()
    {
        var controller = new HomeController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-http" }
            }
        };

        var result = controller.Error();

        var viewResult = result.Should().BeOfType<ViewResult>().Subject;
        var model = viewResult.Model.Should().BeOfType<ErrorViewModel>().Subject;
        model.RequestId.Should().Be("trace-http");
    }
}


