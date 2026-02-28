using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Insight.Shared.Cache.Implementations
{
    /// <summary>
    /// 内存缓存服务实现，基于 IMemoryCache 提供内存缓存功能。
    /// </summary>
    public class MemoryCacheService : Interfaces.ICacheService
    {
        /// <summary>
        /// 内存缓存实例。
        /// </summary>
        private readonly IMemoryCache _cache;

        /// <summary>
        /// 日志记录器。
        /// </summary>
        private readonly ILogger<MemoryCacheService> _logger;

        /// <summary>
        /// 缓存选项配置。
        /// </summary>
        private readonly MemoryCacheEntryOptions _defaultOptions;

        /// <summary>
        /// 初始化内存缓存服务实例。
        /// </summary>
        /// <param name="cache">内存缓存实例</param>
        /// <param name="logger">日志记录器</param>
        public MemoryCacheService(IMemoryCache cache, ILogger<MemoryCacheService> logger)
        {
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
            _logger = logger;

            _defaultOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromMinutes(30))
                .SetPriority(CacheItemPriority.Normal);
        }

        /// <summary>
        /// 异步获取缓存值。
        /// </summary>
        /// <typeparam name="T">缓存值类型</typeparam>
        /// <param name="key">缓存键</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>缓存值，如果不存在则返回 default</returns>
        public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                _logger.LogWarning("尝试使用无效的缓存键获取缓存");
                return default;
            }

            var exists = _cache.TryGetValue(key, out T? value);

            if (exists && value != null)
            {
                _logger.LogDebug("缓存命中，键: {Key}", key);
                return value;
            }

            _logger.LogDebug("缓存未命中，键: {Key}", key);
            return default;
        }

        /// <summary>
        /// 异步设置缓存值。
        /// </summary>
        /// <typeparam name="T">缓存值类型</typeparam>
        /// <param name="key">缓存键</param>
        /// <param name="value">缓存值</param>
        /// <param name="expiry">过期时间</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                _logger.LogWarning("尝试使用无效的缓存键设置缓存");
                return;
            }

            if (value == null)
            {
                _logger.LogWarning("尝试设置空值到缓存，键: {Key}", key);
                return;
            }

            var options = _defaultOptions;

            if (expiry.HasValue)
            {
                options = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(expiry.Value)
                    .SetPriority(CacheItemPriority.Normal);
            }

            _cache.Set(key, value, options);
            _logger.LogDebug("已设置缓存，键: {Key}, 过期时间: {Expiry}", key, expiry?.ToString() ?? "默认滑动过期");
        }

        /// <summary>
        /// 异步移除缓存。
        /// </summary>
        /// <param name="key">缓存键</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                _logger.LogWarning("尝试使用无效的缓存键移除缓存");
                return;
            }

            _cache.Remove(key);
            _logger.LogDebug("已移除缓存，键: {Key}", key);
        }

        /// <summary>
        /// 异步检查缓存键是否存在。
        /// </summary>
        /// <param name="key">缓存键</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>如果存在返回 true，否则返回 false</returns>
        public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            return _cache.TryGetValue(key, out _);
        }
    }
}
