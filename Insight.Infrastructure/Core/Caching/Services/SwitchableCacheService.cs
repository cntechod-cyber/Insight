using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Shared.Cache.Implementations;
using Insight.Shared.Cache.Interfaces;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Core.Caching.Services;

/// <summary>
/// 可切换缓存适配服务。
/// </summary>
public class SwitchableCacheService : ICacheService
{
    /// <summary>
    /// 内存缓存服务。
    /// </summary>
    private readonly MemoryCacheService _memoryCacheService;

    /// <summary>
    /// Redis 缓存服务。
    /// </summary>
    private readonly IRedisCacheService? _redisCacheService;

    /// <summary>
    /// 缓存提供程序设置。
    /// </summary>
    private readonly CachingProviderSettings _settings;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<SwitchableCacheService> _logger;

    /// <summary>
    /// 初始化可切换缓存适配服务实例。
    /// </summary>
    /// <param name="memoryCacheService">内存缓存服务。</param>
    /// <param name="settings">缓存提供程序设置。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="redisCacheService">Redis 缓存服务。</param>
    public SwitchableCacheService(MemoryCacheService memoryCacheService, CachingProviderSettings settings, ILogger<SwitchableCacheService> logger, IRedisCacheService? redisCacheService = null)
    {
        _memoryCacheService = memoryCacheService ?? throw new ArgumentNullException(nameof(memoryCacheService));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _redisCacheService = redisCacheService;
    }

    /// <summary>
    /// 异步获取缓存中的值。
    /// </summary>
    /// <typeparam name="T">缓存值类型。</typeparam>
    /// <param name="key">缓存键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>缓存值。</returns>
    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        return ResolveProvider().GetAsync<T>(key, cancellationToken);
    }

    /// <summary>
    /// 异步设置缓存值。
    /// </summary>
    /// <typeparam name="T">缓存值类型。</typeparam>
    /// <param name="key">缓存键。</param>
    /// <param name="value">缓存值。</param>
    /// <param name="expiry">过期时间。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default)
    {
        return ResolveProvider().SetAsync(key, value, expiry, cancellationToken);
    }

    /// <summary>
    /// 异步移除缓存项。
    /// </summary>
    /// <param name="key">缓存键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        return ResolveProvider().RemoveAsync(key, cancellationToken);
    }

    /// <summary>
    /// 异步检查缓存键是否存在。
    /// </summary>
    /// <param name="key">缓存键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否存在。</returns>
    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        return ResolveProvider().ExistsAsync(key, cancellationToken);
    }

    private ICacheService ResolveProvider()
    {
        if (string.Equals(_settings.Provider, "Redis", StringComparison.OrdinalIgnoreCase))
        {
            if (_redisCacheService != null)
            {
                return _redisCacheService;
            }

            _logger.LogWarning("缓存提供程序配置为 Redis，但未注册 Redis 缓存实现，已回退到内存缓存。");
        }

        return _memoryCacheService;
    }
}



