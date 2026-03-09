using FluentAssertions;
using Insight.Shared.Exceptions;
using NUnit.Framework;

namespace Insight.Tests.Exceptions;

[TestFixture]
public class BusinessExceptionTests
{
    [Test]
    public void Should_SetDefaultErrorCode()
    {
        var exception = new BusinessException("error");

        exception.ErrorCode.Should().Be("BUSINESS_ERROR");
        exception.Message.Should().Be("error");
        exception.Data.Should().NotBeNull();
    }

    [Test]
    public void Should_SetCustomErrorCodeAndInnerException()
    {
        var inner = new InvalidOperationException("inner");
        var exception = new BusinessException("error", "E001", inner);

        exception.ErrorCode.Should().Be("E001");
        exception.InnerException.Should().Be(inner);
    }

    [Test]
    public void Should_UseProvidedData()
    {
        var data = new Dictionary<string, object?> { ["key"] = "value" };
        var exception = new BusinessException("error", "E002", data);

        exception.ErrorCode.Should().Be("E002");
        exception.Data.Should().ContainKey("key");
    }
}
