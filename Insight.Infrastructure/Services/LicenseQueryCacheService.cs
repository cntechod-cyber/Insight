using System.Diagnostics.Metrics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Insight.Application.Models;
using Insight.Infrastructure.Interfaces;
using Insight.Infrastructure.Options;
using Insight.Shared.Cache.Interfaces;

namespace Insight.Infrastructure.Services;

/// <summary>
/// 授权查询缓存服务，提供 L1、L2 与布隆过滤器组合策略。
/// </summary>
public sealed class LicenseQueryCacheService : ILicenseQueryCache
{
    /// <summary>
    /// 缓存指标 Meter。
    /// </summary>
    private static readonly Meter Meter = new("Insight.Cache", "1.0.0");

    /// <summary>
    /// L1 命中计数器。
    /// </summary>
    private static readonly Counter<long> L1HitCounter = Meter.CreateCounter<long>("insight.cache.license.l1.hit");

    /// <summary>
    /// L1 未命中计数器。
    /// </summary>
    private static readonly Counter<long> L1MissCounter = Meter.CreateCounter<long>("insight.cache.license.l1.miss");

    /// <summary>
    /// L2 命中计数器。
    /// </summary>
    private static readonly Counter<long> L2HitCounter = Meter.CreateCounter<long>("insight.cache.license.l2.hit");

    /// <summary>
    /// L2 未命中计数器。
    /// </summary>
    private static readonly Counter<long> L2MissCounter = Meter.CreateCounter<long>("insight.cache.license.l2.miss");

    /// <summary>
    /// Bloom 直接短路计数器。
    /// </summary>
    private static readonly Counter<long> BloomBypassCounter = Meter.CreateCounter<long>("insight.cache.license.bloom.bypass");

    /// <summary>
    /// 数据源命中计数器。
    /// </summary>
    private static readonly Counter<long> DbHitCounter = Meter.CreateCounter<long>("insight.cache.license.db.hit");

    /// <summary>
    /// 数据源未命中计数器。
    /// </summary>
    private static readonly Counter<long> DbMissCounter = Meter.CreateCounter<long>("insight.cache.license.db.miss");

    /// <summary>
    /// L1 内存缓存。
    /// </summary>
    private readonly IMemoryCache _memoryCache;

    /// <summary>
    /// L2 Redis 缓存服务。
    /// </summary>
    private readonly IRedisCacheService? _redisCacheService;

    /// <summary>
    /// 缓存配置。
    /// </summary>
    private readonly CachingProviderSettings _settings;

    /// <summary>
    /// 已存在授权键 Bloom。
    /// </summary>
    private readonly InMemoryBloomFilter _knownExistingBloom;

    /// <summary>
    /// 已缺失授权键 Bloom。
    /// </summary>
    private readonly InMemoryBloomFilter _knownMissingBloom;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<LicenseQueryCacheService> _logger;

    /// <summary>
    /// 初始化授权查询缓存服务实例。
    /// </summary>
    /// <param name="memoryCache">L1 缓存实例。</param>
    /// <param name="settings">缓存配置。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="redisCacheService">L2 缓存服务。</param>
    public LicenseQueryCacheService(
        IMemoryCache memoryCache,
        CachingProviderSettings settings,
        ILogger<LicenseQueryCacheService> logger,
        IRedisCacheService? redisCacheService = null)
    {
        _memoryCache = memoryCache ?? throw new ArgumentNullException(nameof(memoryCache));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _redisCacheService = redisCacheService;
        _knownExistingBloom = new InMemoryBloomFilter(_settings.BloomFilterSize, _settings.BloomFilterHashCount);
        _knownMissingBloom = new InMemoryBloomFilter(_settings.BloomFilterSize, _settings.BloomFilterHashCount);
    }

    /// <summary>
    /// 获取授权摘要，按 L1、L2、数据源的优先级读取并自动回填。
    /// </summary>
    /// <param name="licenseKey">授权密钥。</param>
    /// <param name="sourceFactory">数据源回调。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>授权摘要；不存在时返回 <c>null</c>。</returns>
    public async Task<LicenseSummary?> GetOrLoadAsync(
        string licenseKey,
        Func<CancellationToken, Task<LicenseSummary?>> sourceFactory,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(licenseKey))
        {
            return null;
        }

        if (sourceFactory == null)
        {
            throw new ArgumentNullException(nameof(sourceFactory));
        }

        string normalizedKey = licenseKey.Trim();
        string cacheKey = BuildCacheKey(normalizedKey);
        if (_knownMissingBloom.MightContain(normalizedKey) && !_knownExistingBloom.MightContain(normalizedKey))
        {
            BloomBypassCounter.Add(1);
            return null;
        }

        if (_memoryCache.TryGetValue(cacheKey, out LicenseSummary? l1Value))
        {
            L1HitCounter.Add(1);
            _knownExistingBloom.Add(normalizedKey);
            return l1Value;
        }

        L1MissCounter.Add(1);
        IRedisCacheService? redisCache = ResolveRedisCache();
        if (redisCache != null)
        {
            LicenseSummary? l2Value = await redisCache.GetAsync<LicenseSummary>(cacheKey, cancellationToken);
            if (l2Value != null)
            {
                L2HitCounter.Add(1);
                _memoryCache.Set(cacheKey, l2Value, TimeSpan.FromSeconds(_settings.LicenseCacheL1TtlSeconds));
                _knownExistingBloom.Add(normalizedKey);
                return l2Value;
            }

            L2MissCounter.Add(1);
        }

        LicenseSummary? dbValue = await sourceFactory(cancellationToken);
        if (dbValue == null)
        {
            DbMissCounter.Add(1);
            _knownMissingBloom.Add(normalizedKey);
            return null;
        }

        DbHitCounter.Add(1);
        _knownExistingBloom.Add(normalizedKey);
        _memoryCache.Set(cacheKey, dbValue, TimeSpan.FromSeconds(_settings.LicenseCacheL1TtlSeconds));
        if (redisCache != null)
        {
            await redisCache.SetAsync(cacheKey, dbValue, TimeSpan.FromSeconds(_settings.LicenseCacheL2TtlSeconds), cancellationToken);
        }

        return dbValue;
    }

    /// <summary>
    /// 失效授权查询缓存。
    /// </summary>
    /// <param name="licenseKey">授权密钥。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task InvalidateAsync(string licenseKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(licenseKey))
        {
            return;
        }

        string normalizedKey = licenseKey.Trim();
        string cacheKey = BuildCacheKey(normalizedKey);
        _memoryCache.Remove(cacheKey);
        IRedisCacheService? redisCache = ResolveRedisCache();
        if (redisCache != null)
        {
            await redisCache.RemoveAsync(cacheKey, cancellationToken);
        }
    }

    /// <summary>
    /// 将已存在授权数据写入缓存并标记存在 Bloom。
    /// </summary>
    /// <param name="summary">授权摘要。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task MarkExistingAsync(LicenseSummary summary, CancellationToken cancellationToken = default)
    {
        string normalizedKey = summary.LicenseKey.Trim();
        string cacheKey = BuildCacheKey(normalizedKey);
        _knownExistingBloom.Add(normalizedKey);
        _memoryCache.Set(cacheKey, summary, TimeSpan.FromSeconds(_settings.LicenseCacheL1TtlSeconds));
        IRedisCacheService? redisCache = ResolveRedisCache();
        if (redisCache != null)
        {
            await redisCache.SetAsync(cacheKey, summary, TimeSpan.FromSeconds(_settings.LicenseCacheL2TtlSeconds), cancellationToken);
        }
    }

    /// <summary>
    /// 根据配置解析可用的 L2 Redis 缓存服务。
    /// </summary>
    /// <returns>可用的 Redis 缓存服务；不可用时返回 <c>null</c>。</returns>
    private IRedisCacheService? ResolveRedisCache()
    {
        if (string.Equals(_settings.Provider, "Redis", StringComparison.OrdinalIgnoreCase) && _redisCacheService != null)
        {
            return _redisCacheService;
        }

        if (string.Equals(_settings.Provider, "Redis", StringComparison.OrdinalIgnoreCase) && _redisCacheService == null)
        {
            _logger.LogWarning("缓存提供程序配置为 Redis，但未注册 Redis 缓存实现，License 查询回退为 L1。");
        }

        return null;
    }

    /// <summary>
    /// 构建授权摘要缓存键。
    /// </summary>
    /// <param name="normalizedKey">标准化授权密钥。</param>
    /// <returns>缓存键。</returns>
    private static string BuildCacheKey(string normalizedKey)
    {
        return $"license:summary:{normalizedKey}";
    }
}
