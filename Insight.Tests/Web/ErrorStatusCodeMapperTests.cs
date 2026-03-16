using FluentAssertions;
using Insight.Web.Core.Extensions;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class ErrorStatusCodeMapperTests
{
    [Test]
    public void Should_MapKnownErrorCodes()
    {
        ErrorStatusCodeMapper.Map("UNAUTHORIZED").Should().Be(401);
        ErrorStatusCodeMapper.Map("FORBIDDEN").Should().Be(403);
        ErrorStatusCodeMapper.Map("NOT_FOUND").Should().Be(404);
        ErrorStatusCodeMapper.Map("TOO_MANY_REQUESTS").Should().Be(429);
        ErrorStatusCodeMapper.Map("VALIDATION_ERROR").Should().Be(400);
        ErrorStatusCodeMapper.Map("VALIDATION_FAILED").Should().Be(400);
        ErrorStatusCodeMapper.Map("BUSINESS_RULE_VIOLATION").Should().Be(409);
        ErrorStatusCodeMapper.Map("IDEMPOTENCY_IN_PROGRESS").Should().Be(409);
        ErrorStatusCodeMapper.Map("INTERNAL_ERROR").Should().Be(500);
    }

    [Test]
    public void Should_MapUnknownOrEmptyErrorCode()
    {
        ErrorStatusCodeMapper.Map(null).Should().Be(400);
        ErrorStatusCodeMapper.Map(" ").Should().Be(400);
        ErrorStatusCodeMapper.Map("UNKNOWN").Should().Be(400);
    }
}


