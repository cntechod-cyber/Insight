using FluentAssertions;
using Insight.Web.Extensions;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class ErrorStatusCodeMapperTests
{
    [TestCase("UNAUTHORIZED", 401)]
    [TestCase("FORBIDDEN", 403)]
    [TestCase("TOO_MANY_REQUESTS", 429)]
    [TestCase("INTERNAL_ERROR", 500)]
    [TestCase("UNKNOWN_CODE", 400)]
    [TestCase(null, 400)]
    public void Should_MapStatusCode(string? errorCode, int expectedStatusCode)
    {
        int statusCode = ErrorStatusCodeMapper.Map(errorCode);

        statusCode.Should().Be(expectedStatusCode);
    }
}
