using FluentAssertions;
using Insight.Application.Queries;
using Insight.Web.Services;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class GetFeatureFlagQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnEnabled_When_FlagIsKnown()
    {
        var handler = new GetFeatureFlagQueryHandler();
        var query = new GetFeatureFlagQuery
        {
            FlagName = "StrictHardwareGuard"
        };

        var result = await handler.HandleAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Enabled.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_FlagNameIsEmpty()
    {
        var handler = new GetFeatureFlagQueryHandler();
        var query = new GetFeatureFlagQuery
        {
            FlagName = string.Empty
        };

        var result = await handler.HandleAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("FEATURE_FLAG_REQUIRED");
    }
}
