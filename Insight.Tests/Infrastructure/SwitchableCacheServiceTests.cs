using FluentAssertions;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services;
using Insight.Shared.Cache.Implementations;
using Insight.Shared.Cache.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class SwitchableCacheServiceTests
{
    [Test]
    public async Task Should_UseMemoryCache_When_ProviderIsMemory()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var memoryService = new MemoryCacheService(memoryCache, new Mock<ILogger<MemoryCacheService>>().Object);
        var service = new SwitchableCacheService(
            memoryService,
            new CachingProviderSettings { Provider = "Memory" },
            new Mock<ILogger<SwitchableCacheService>>().Object);

        await service.SetAsync("cache-key-1", "value-1", TimeSpan.FromMinutes(1), CancellationToken.None);
        string? value = await service.GetAsync<string>("cache-key-1", CancellationToken.None);

        value.Should().Be("value-1");
    }

    [Test]
    public async Task Should_UseRedisCache_When_ProviderIsRedisAndRedisExists()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var memoryService = new MemoryCacheService(memoryCache, new Mock<ILogger<MemoryCacheService>>().Object);
        var redisService = new Mock<IRedisCacheService>();
        redisService.Setup(x => x.GetAsync<string>("cache-key-2", It.IsAny<CancellationToken>())).ReturnsAsync("redis-value");
        var service = new SwitchableCacheService(
            memoryService,
            new CachingProviderSettings { Provider = "Redis" },
            new Mock<ILogger<SwitchableCacheService>>().Object,
            redisService.Object);

        string? value = await service.GetAsync<string>("cache-key-2", CancellationToken.None);

        value.Should().Be("redis-value");
        redisService.Verify(x => x.GetAsync<string>("cache-key-2", It.IsAny<CancellationToken>()), Times.Once);
    }
}
