using FluentAssertions;
using Insight.Web.Extensions;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class ErrorStatusCodeMapperTests
{
    [TestCase("UNAUTHORIZED", 401)]
    [TestCase("FORBIDDEN", 403)]
    [TestCase("NOT_FOUND", 404)]
    [TestCase("TOO_MANY_REQUESTS", 429)]
    [TestCase("VALIDATION_ERROR", 400)]
    [TestCase("VALIDATION_FAILED", 400)]
    [TestCase("BUSINESS_RULE_VIOLATION", 409)]
    [TestCase("IDEMPOTENCY_IN_PROGRESS", 409)]
    [TestCase("INTERNAL_ERROR", 500)]
    [TestCase("UNKNOWN_CODE", 400)]
    [TestCase(null, 400)]
    public void Should_MapStatusCode(string? errorCode, int expectedStatusCode)
    {
        int statusCode = ErrorStatusCodeMapper.Map(errorCode);

        statusCode.Should().Be(expectedStatusCode);
    }
}
