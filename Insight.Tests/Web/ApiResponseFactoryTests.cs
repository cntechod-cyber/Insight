using FluentAssertions;
using Insight.Web.Core.Extensions;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class ApiResponseFactoryTests
{
    [Test]
    public void Should_CreateSuccessResponse_When_SuccessCalled()
    {
        var response = ApiResponseFactory.Success("trace-factory", new { Value = 1 }, "ok");

        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-factory");
        response.Error.Should().BeNull();
    }

    [Test]
    public void Should_CreateFailureResponse_When_FailureCalled()
    {
        var response = ApiResponseFactory.Failure("trace-factory-fail", "failed", "E_FAIL", new[] { "x1" });

        response.Success.Should().BeFalse();
        response.TraceId.Should().Be("trace-factory-fail");
        response.Code.Should().Be("E_FAIL");
        response.Errors.Should().BeEquivalentTo(new[] { "x1" });
    }
}


