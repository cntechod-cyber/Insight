using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Messaging.Queries;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class GetFeatureFlagQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnEnabled_When_FlagIsKnown()
    {
        var featureFlagService = new Mock<IFeatureFlagService>();
        featureFlagService
            .Setup(x => x.IsEnabledAsync("GeneralFeature", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var handler = new GetFeatureFlagQueryHandler(featureFlagService.Object);
        var query = new GetFeatureFlagQuery
        {
            FlagName = "GeneralFeature"
        };

        var result = await handler.HandleAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Enabled.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_FlagNameIsEmpty()
    {
        var featureFlagService = new Mock<IFeatureFlagService>();
        var handler = new GetFeatureFlagQueryHandler(featureFlagService.Object);
        var query = new GetFeatureFlagQuery
        {
            FlagName = string.Empty
        };

        var result = await handler.HandleAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("FEATURE_FLAG_REQUIRED");
    }
}


