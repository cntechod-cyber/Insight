using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class SwitchableFeatureFlagServiceTests
{
    [Test]
    public async Task Should_UseRedisFeatureFlagService_When_Configured()
    {
        var settings = new CachingProviderSettings { Provider = "Redis" };
        var logger = new Mock<ILogger<SwitchableFeatureFlagService>>();
        var memoryService = new InMemoryFeatureFlagService(new FeatureFlagSettings(), new Mock<ILogger<InMemoryFeatureFlagService>>().Object);
        var redisService = new Mock<IRedisFeatureFlagService>();
        redisService.Setup(x => x.IsEnabledAsync("flag-a", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = new SwitchableFeatureFlagService(memoryService, settings, logger.Object, redisService.Object);

        bool result = await service.IsEnabledAsync("flag-a", CancellationToken.None);

        result.Should().BeTrue();
        redisService.Verify(x => x.IsEnabledAsync("flag-a", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_FallbackToMemory_When_RedisServiceMissing()
    {
        var settings = new CachingProviderSettings { Provider = "Redis" };
        var logger = new Mock<ILogger<SwitchableFeatureFlagService>>();
        var memoryService = new InMemoryFeatureFlagService(new FeatureFlagSettings
        {
            Defaults = new Dictionary<string, bool> { ["flag-b"] = true }
        }, new Mock<ILogger<InMemoryFeatureFlagService>>().Object);
        var service = new SwitchableFeatureFlagService(memoryService, settings, logger.Object);

        bool result = await service.IsEnabledAsync("flag-b", CancellationToken.None);

        result.Should().BeTrue();
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("Redis")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Test]
    public async Task Should_UseMemory_When_ProviderIsMemory()
    {
        var settings = new CachingProviderSettings { Provider = "Memory" };
        var logger = new Mock<ILogger<SwitchableFeatureFlagService>>();
        var memoryService = new InMemoryFeatureFlagService(new FeatureFlagSettings
        {
            Defaults = new Dictionary<string, bool> { ["flag-c"] = true }
        }, new Mock<ILogger<InMemoryFeatureFlagService>>().Object);
        var service = new SwitchableFeatureFlagService(memoryService, settings, logger.Object);

        bool result = await service.IsEnabledAsync("flag-c", CancellationToken.None);

        result.Should().BeTrue();
    }
}


