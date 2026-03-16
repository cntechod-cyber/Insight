using FluentAssertions;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services;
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

    [Test]
    public async Task Should_UseRedisCache_ForAllOperations()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var memoryService = new MemoryCacheService(memoryCache, new Mock<ILogger<MemoryCacheService>>().Object);
        var redisService = new Mock<IRedisCacheService>();
        redisService.Setup(x => x.GetAsync<string>("cache-key-3", It.IsAny<CancellationToken>())).ReturnsAsync("redis-value-3");
        redisService.Setup(x => x.ExistsAsync("cache-key-3", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = new SwitchableCacheService(
            memoryService,
            new CachingProviderSettings { Provider = "Redis" },
            new Mock<ILogger<SwitchableCacheService>>().Object,
            redisService.Object);

        string? value = await service.GetAsync<string>("cache-key-3", CancellationToken.None);
        await service.SetAsync("cache-key-3", "redis-value-3", TimeSpan.FromMinutes(1), CancellationToken.None);
        await service.RemoveAsync("cache-key-3", CancellationToken.None);
        bool exists = await service.ExistsAsync("cache-key-3", CancellationToken.None);

        value.Should().Be("redis-value-3");
        exists.Should().BeTrue();
        redisService.Verify(x => x.GetAsync<string>("cache-key-3", It.IsAny<CancellationToken>()), Times.Once);
        redisService.Verify(x => x.SetAsync("cache-key-3", "redis-value-3", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
        redisService.Verify(x => x.RemoveAsync("cache-key-3", It.IsAny<CancellationToken>()), Times.Once);
        redisService.Verify(x => x.ExistsAsync("cache-key-3", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_FallbackToMemory_When_RedisProviderWithoutService()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var memoryService = new MemoryCacheService(memoryCache, new Mock<ILogger<MemoryCacheService>>().Object);
        var logger = new Mock<ILogger<SwitchableCacheService>>();
        var service = new SwitchableCacheService(
            memoryService,
            new CachingProviderSettings { Provider = "Redis" },
            logger.Object);

        await service.SetAsync("cache-key-4", "memory-value-4", TimeSpan.FromMinutes(1), CancellationToken.None);
        string? value = await service.GetAsync<string>("cache-key-4", CancellationToken.None);

        value.Should().Be("memory-value-4");
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("Redis")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }
}


