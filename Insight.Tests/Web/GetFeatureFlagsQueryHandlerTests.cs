using FluentAssertions;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class GetFeatureFlagsQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnOrderedFlags_When_StatesExist()
    {
        var featureFlagService = new Mock<IFeatureFlagService>();
        featureFlagService
            .Setup(x => x.GetStatesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, bool>
            {
                ["feature-b"] = false,
                ["feature-a"] = true
            });
        var handler = new GetFeatureFlagsQueryHandler(featureFlagService.Object);

        var result = await handler.HandleAsync(new GetFeatureFlagsQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(2);
        result.Value.Select(item => item.FlagName).Should().ContainInOrder("feature-a", "feature-b");
    }
}
