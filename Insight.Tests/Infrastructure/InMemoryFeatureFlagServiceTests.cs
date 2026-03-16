using FluentAssertions;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class InMemoryFeatureFlagServiceTests
{
    [Test]
    public async Task Should_ReturnFalse_When_FlagNameInvalid()
    {
        var settings = new FeatureFlagSettings();
        var logger = new Mock<ILogger<InMemoryFeatureFlagService>>();
        var service = new InMemoryFeatureFlagService(settings, logger.Object);

        bool result = await service.IsEnabledAsync(" ", CancellationToken.None);

        result.Should().BeFalse();
    }

    [Test]
    public async Task Should_ReturnTrue_When_FlagEnabled()
    {
        var settings = new FeatureFlagSettings
        {
            Defaults = new Dictionary<string, bool>
            {
                ["TestFlag"] = true
            }
        };
        var logger = new Mock<ILogger<InMemoryFeatureFlagService>>();
        var service = new InMemoryFeatureFlagService(settings, logger.Object);

        bool result = await service.IsEnabledAsync("TestFlag", CancellationToken.None);

        result.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnFalse_When_FlagDisabledOrMissing()
    {
        var settings = new FeatureFlagSettings
        {
            Defaults = new Dictionary<string, bool>
            {
                ["DisabledFlag"] = false
            }
        };
        var logger = new Mock<ILogger<InMemoryFeatureFlagService>>();
        var service = new InMemoryFeatureFlagService(settings, logger.Object);

        bool disabled = await service.IsEnabledAsync("DisabledFlag", CancellationToken.None);
        bool missing = await service.IsEnabledAsync("MissingFlag", CancellationToken.None);

        disabled.Should().BeFalse();
        missing.Should().BeFalse();
    }
}


