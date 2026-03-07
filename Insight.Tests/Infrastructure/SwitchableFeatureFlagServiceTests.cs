using FluentAssertions;
using Insight.Application.Interfaces;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class SwitchableFeatureFlagServiceTests
{
    [Test]
    public async Task Should_UseMemoryService_When_ProviderIsMemory()
    {
        var memoryService = new InMemoryFeatureFlagService(
            new FeatureFlagSettings
            {
                Defaults = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
                {
                    ["AuditOutboxWorker"] = true
                }
            },
            new Mock<ILogger<InMemoryFeatureFlagService>>().Object);

        var service = new SwitchableFeatureFlagService(
            memoryService,
            new CachingProviderSettings { Provider = "Memory" },
            new Mock<ILogger<SwitchableFeatureFlagService>>().Object);

        bool enabled = await service.IsEnabledAsync("AuditOutboxWorker", CancellationToken.None);

        enabled.Should().BeTrue();
    }

    [Test]
    public async Task Should_UseRedisService_When_ProviderIsRedisAndRedisExists()
    {
        var redisService = new Mock<IRedisFeatureFlagService>();
        redisService
            .Setup(x => x.IsEnabledAsync("StrictHardwareGuard", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = new SwitchableFeatureFlagService(
            new InMemoryFeatureFlagService(
                new FeatureFlagSettings(),
                new Mock<ILogger<InMemoryFeatureFlagService>>().Object),
            new CachingProviderSettings { Provider = "Redis" },
            new Mock<ILogger<SwitchableFeatureFlagService>>().Object,
            redisService.Object);

        bool enabled = await service.IsEnabledAsync("StrictHardwareGuard", CancellationToken.None);

        enabled.Should().BeTrue();
        redisService.Verify(x => x.IsEnabledAsync("StrictHardwareGuard", It.IsAny<CancellationToken>()), Times.Once);
    }
}
