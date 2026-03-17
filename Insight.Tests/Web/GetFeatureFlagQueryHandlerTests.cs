using FluentAssertions;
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
            .Setup(x => x.GetStateAsync("GeneralFeature", It.IsAny<CancellationToken>()))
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
    public async Task Should_ReturnNullValue_When_FlagDoesNotExist()
    {
        var featureFlagService = new Mock<IFeatureFlagService>();
        featureFlagService
            .Setup(x => x.GetStateAsync("MissingFeature", It.IsAny<CancellationToken>()))
            .ReturnsAsync((bool?)null);
        var handler = new GetFeatureFlagQueryHandler(featureFlagService.Object);
        var query = new GetFeatureFlagQuery
        {
            FlagName = "MissingFeature"
        };

        var result = await handler.HandleAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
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
