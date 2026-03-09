using FluentAssertions;
using Insight.Application.Models;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services;
using Insight.Shared.Cache.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class LicenseQueryCacheServiceTests
{
    [Test]
    public async Task Should_ReturnNull_When_KeyInvalid()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var settings = CreateSettings();
        var logger = new Mock<ILogger<LicenseQueryCacheService>>();
        var service = new LicenseQueryCacheService(memoryCache, settings, logger.Object);

        LicenseSummary? result = await service.GetOrLoadAsync(" ", _ => Task.FromResult<LicenseSummary?>(null), CancellationToken.None);

        result.Should().BeNull();
    }

    [Test]
    public void Should_Throw_When_SourceFactoryNull()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var settings = CreateSettings();
        var logger = new Mock<ILogger<LicenseQueryCacheService>>();
        var service = new LicenseQueryCacheService(memoryCache, settings, logger.Object);

        Func<Task> action = () => service.GetOrLoadAsync("LIC-1", null!, CancellationToken.None);

        action.Should().ThrowAsync<ArgumentNullException>();
    }

    [Test]
    public async Task Should_ReturnL1Value_When_CacheHit()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var settings = CreateSettings();
        var logger = new Mock<ILogger<LicenseQueryCacheService>>();
        var service = new LicenseQueryCacheService(memoryCache, settings, logger.Object);
        LicenseSummary summary = CreateSummary("LIC-1");
        memoryCache.Set("license:summary:LIC-1", summary, TimeSpan.FromSeconds(60));
        var called = false;

        LicenseSummary? result = await service.GetOrLoadAsync("LIC-1", _ =>
        {
            called = true;
            return Task.FromResult<LicenseSummary?>(null);
        }, CancellationToken.None);

        result.Should().Be(summary);
        called.Should().BeFalse();
    }

    [Test]
    public async Task Should_ReturnL2Value_When_RedisHit()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var settings = CreateSettings(provider: "Redis");
        var logger = new Mock<ILogger<LicenseQueryCacheService>>();
        var redis = new Mock<IRedisCacheService>();
        LicenseSummary summary = CreateSummary("LIC-2");
        redis.Setup(x => x.GetAsync<LicenseSummary>("license:summary:LIC-2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(summary);
        var service = new LicenseQueryCacheService(memoryCache, settings, logger.Object, redis.Object);

        LicenseSummary? result = await service.GetOrLoadAsync("LIC-2", _ => Task.FromResult<LicenseSummary?>(null), CancellationToken.None);

        result.Should().Be(summary);
        redis.Verify(x => x.GetAsync<LicenseSummary>("license:summary:LIC-2", It.IsAny<CancellationToken>()), Times.Once);
        memoryCache.TryGetValue("license:summary:LIC-2", out LicenseSummary? cached).Should().BeTrue();
        cached.Should().Be(summary);
    }

    [Test]
    public async Task Should_LogWarning_When_RedisProviderWithoutService()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var settings = CreateSettings(provider: "Redis");
        var logger = new Mock<ILogger<LicenseQueryCacheService>>();
        var service = new LicenseQueryCacheService(memoryCache, settings, logger.Object);

        LicenseSummary? result = await service.GetOrLoadAsync("LIC-LOG", _ => Task.FromResult<LicenseSummary?>(CreateSummary("LIC-LOG")), CancellationToken.None);

        result.Should().NotBeNull();
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("Redis")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Test]
    public async Task Should_BypassSource_When_KeyKnownMissing()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var settings = CreateSettings();
        var logger = new Mock<ILogger<LicenseQueryCacheService>>();
        var service = new LicenseQueryCacheService(memoryCache, settings, logger.Object);
        var callCount = 0;

        LicenseSummary? first = await service.GetOrLoadAsync("LIC-3", _ =>
        {
            callCount++;
            return Task.FromResult<LicenseSummary?>(null);
        }, CancellationToken.None);
        LicenseSummary? second = await service.GetOrLoadAsync("LIC-3", _ =>
        {
            callCount++;
            return Task.FromResult<LicenseSummary?>(CreateSummary("LIC-3"));
        }, CancellationToken.None);

        first.Should().BeNull();
        second.Should().BeNull();
        callCount.Should().Be(1);
    }

    [Test]
    public async Task Should_WriteCaches_When_MarkExistingCalled()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var settings = CreateSettings(provider: "Redis");
        var logger = new Mock<ILogger<LicenseQueryCacheService>>();
        var redis = new Mock<IRedisCacheService>();
        LicenseSummary summary = CreateSummary("LIC-4");
        var service = new LicenseQueryCacheService(memoryCache, settings, logger.Object, redis.Object);

        await service.MarkExistingAsync(summary, CancellationToken.None);

        memoryCache.TryGetValue("license:summary:LIC-4", out LicenseSummary? cached).Should().BeTrue();
        cached.Should().Be(summary);
        redis.Verify(x => x.SetAsync("license:summary:LIC-4", summary, It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_LoadFromSource_When_L2Miss()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var settings = CreateSettings(provider: "Redis");
        var logger = new Mock<ILogger<LicenseQueryCacheService>>();
        var redis = new Mock<IRedisCacheService>();
        redis.Setup(x => x.GetAsync<LicenseSummary>("license:summary:LIC-6", It.IsAny<CancellationToken>()))
            .ReturnsAsync((LicenseSummary?)null);
        LicenseSummary summary = CreateSummary("LIC-6");
        var service = new LicenseQueryCacheService(memoryCache, settings, logger.Object, redis.Object);

        LicenseSummary? result = await service.GetOrLoadAsync("LIC-6", _ => Task.FromResult<LicenseSummary?>(summary), CancellationToken.None);

        result.Should().Be(summary);
        redis.Verify(x => x.GetAsync<LicenseSummary>("license:summary:LIC-6", It.IsAny<CancellationToken>()), Times.Once);
        redis.Verify(x => x.SetAsync("license:summary:LIC-6", summary, It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_RemoveCaches_When_InvalidateCalled()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var settings = CreateSettings(provider: "Redis");
        var logger = new Mock<ILogger<LicenseQueryCacheService>>();
        var redis = new Mock<IRedisCacheService>();
        LicenseSummary summary = CreateSummary("LIC-5");
        memoryCache.Set("license:summary:LIC-5", summary, TimeSpan.FromSeconds(60));
        var service = new LicenseQueryCacheService(memoryCache, settings, logger.Object, redis.Object);

        await service.InvalidateAsync("LIC-5", CancellationToken.None);

        memoryCache.TryGetValue("license:summary:LIC-5", out _).Should().BeFalse();
        redis.Verify(x => x.RemoveAsync("license:summary:LIC-5", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_SkipInvalidate_When_KeyInvalid()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var settings = CreateSettings(provider: "Redis");
        var logger = new Mock<ILogger<LicenseQueryCacheService>>();
        var redis = new Mock<IRedisCacheService>();
        var service = new LicenseQueryCacheService(memoryCache, settings, logger.Object, redis.Object);

        await service.InvalidateAsync(" ", CancellationToken.None);

        redis.Verify(x => x.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static CachingProviderSettings CreateSettings(string provider = "Memory")
    {
        return new CachingProviderSettings
        {
            Provider = provider,
            LicenseCacheL1TtlSeconds = 60,
            LicenseCacheL2TtlSeconds = 300,
            BloomFilterSize = 256,
            BloomFilterHashCount = 3
        };
    }

    private static LicenseSummary CreateSummary(string key)
    {
        return new LicenseSummary(1, key, "Active", DateTime.UtcNow, DateTime.UtcNow.AddDays(1), null);
    }
}
