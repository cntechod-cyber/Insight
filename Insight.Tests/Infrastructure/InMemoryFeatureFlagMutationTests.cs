using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class InMemoryFeatureFlagMutationTests
{
    [Test]
    public async Task Should_CreateUpdateAndDelete_FeatureFlag()
    {
        var settings = new FeatureFlagSettings();
        var logger = new Mock<ILogger<InMemoryFeatureFlagService>>();
        var service = new InMemoryFeatureFlagService(settings, logger.Object);

        bool? created = await service.CreateAsync("FeatureA", true, CancellationToken.None);
        bool? updated = await service.UpdateAsync("FeatureA", false, CancellationToken.None);
        bool deleted = await service.DeleteAsync("FeatureA", CancellationToken.None);
        bool? stateAfterDelete = await service.GetStateAsync("FeatureA", CancellationToken.None);

        created.Should().BeTrue();
        updated.Should().BeFalse();
        deleted.Should().BeTrue();
        stateAfterDelete.Should().BeNull();
    }

    [Test]
    public async Task Should_ReturnNull_When_CreatingDuplicateFeatureFlag()
    {
        var settings = new FeatureFlagSettings
        {
            Defaults = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
            {
                ["FeatureA"] = true
            }
        };
        var logger = new Mock<ILogger<InMemoryFeatureFlagService>>();
        var service = new InMemoryFeatureFlagService(settings, logger.Object);

        bool? created = await service.CreateAsync("FeatureA", false, CancellationToken.None);

        created.Should().BeNull();
    }
}
