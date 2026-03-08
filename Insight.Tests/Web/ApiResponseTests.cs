using FluentAssertions;
using Insight.Shared.Results.Models;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class ApiResponseTests
{
    [Test]
    public void Should_CreateSuccessResponse_When_OkCalled()
    {
        var data = new { Value = 1 };

        var response = ApiResponse.Ok("trace-1", data, "done");

        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-1");
        response.Message.Should().BeEmpty();
        response.Data.Should().Be(data);
        response.Code.Should().BeNull();
        response.Errors.Should().BeNull();
        response.Error.Should().BeNull();
        response.Timestamp.Should().NotBe(default);
    }

    [Test]
    public void Should_CreateFailedResponse_When_FailCalled()
    {
        var errors = new[] { "e1", "e2" };

        var response = ApiResponse.Fail("trace-2", "failed", "E_BAD", errors);

        response.Success.Should().BeFalse();
        response.TraceId.Should().Be("trace-2");
        response.Message.Should().Be("failed");
        response.Code.Should().Be("E_BAD");
        response.Errors.Should().Equal("e1", "e2");
        response.Error.Should().NotBeNull();
        response.Error!.Details.Should().Equal("e1", "e2");
        response.Data.Should().BeNull();
        response.Timestamp.Should().NotBe(default);
    }
}
