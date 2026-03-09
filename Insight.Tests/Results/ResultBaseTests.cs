using FluentAssertions;
using Insight.Shared.Results.Abstracts;
using Insight.Shared.Results.Interfaces;
using NUnit.Framework;

namespace Insight.Tests.Results;

[TestFixture]
public class ResultBaseTests
{
    [Test]
    public void Should_CreateSuccessResult()
    {
        IResult result = ResultBase.Success();

        result.IsSuccess.Should().BeTrue();
        result.ErrorMessage.Should().BeNull();
    }

    [Test]
    public void Should_CreateFailureResult()
    {
        IResult result = ResultBase.Fail("error", "E001");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("error");
        result.ErrorCode.Should().Be("E001");
    }
}
