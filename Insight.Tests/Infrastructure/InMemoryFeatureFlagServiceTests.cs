using FluentAssertions;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class InMemoryFeatureFlagServiceTests
{
    [Test]
    public async Task Should_ReturnTrue_When_FlagIsEnabled()
    {
        var settings = new FeatureFlagSettings
        {
            Defaults = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
            {
                ["StrictHardwareGuard"] = true
            }
        };
        var service = new InMemoryFeatureFlagService(settings, new Mock<ILogger<InMemoryFeatureFlagService>>().Object);

        bool enabled = await service.IsEnabledAsync("StrictHardwareGuard", CancellationToken.None);

        enabled.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnFalse_When_FlagNotConfigured()
    {
        var service = new InMemoryFeatureFlagService(
            new FeatureFlagSettings(),
            new Mock<ILogger<InMemoryFeatureFlagService>>().Object);

        bool enabled = await service.IsEnabledAsync("UnknownFlag", CancellationToken.None);

        enabled.Should().BeFalse();
    }
}
