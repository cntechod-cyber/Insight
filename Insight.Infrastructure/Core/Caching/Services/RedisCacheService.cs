using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Shared.Cache.Interfaces;
using StackExchange.Redis;
using System.Text.Json;

namespace Insight.Infrastructure.Core.Caching.Services;

/// <summary>
/// Redis 缓存服务实现。
/// </summary>
public sealed class RedisCacheService : IRedisCacheService
{
    /// <summary>
    /// Redis 连接复用器。
    /// </summary>
    private readonly IConnectionMultiplexer _connectionMultiplexer;

    /// <summary>
    /// 缓存提供程序配置。
    /// </summary>
    private readonly CachingProviderSettings _settings;

    /// <summary>
    /// 初始化 Redis 缓存服务实例。
    /// </summary>
    /// <param name="connectionMultiplexer">Redis 连接复用器。</param>
    /// <param name="settings">缓存配置。</param>
    public RedisCacheService(IConnectionMultiplexer connectionMultiplexer, CachingProviderSettings settings)
    {
        _connectionMultiplexer = connectionMultiplexer ?? throw new ArgumentNullException(nameof(connectionMultiplexer));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    /// <summary>
    /// 从 Redis 中读取缓存值。
    /// </summary>
    /// <typeparam name="T">缓存值类型。</typeparam>
    /// <param name="key">缓存键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>缓存值，未命中时返回默认值。</returns>
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        ValidateKey(key);
        cancellationToken.ThrowIfCancellationRequested();
        RedisValue value = await _connectionMultiplexer.GetDatabase().StringGetAsync(key);
        if (value.IsNullOrEmpty)
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(value.ToString());
    }

    /// <summary>
    /// 将值写入 Redis 缓存。
    /// </summary>
    /// <typeparam name="T">缓存值类型。</typeparam>
    /// <param name="key">缓存键。</param>
    /// <param name="value">缓存值。</param>
    /// <param name="expiry">过期时间。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default)
    {
        ValidateKey(key);
        cancellationToken.ThrowIfCancellationRequested();
        string payload = JsonSerializer.Serialize(value);
        IDatabase database = _connectionMultiplexer.GetDatabase();
        await database.StringSetAsync(key, payload);
        if (expiry.HasValue)
        {
            await database.KeyExpireAsync(key, expiry.Value);
        }
    }

    /// <summary>
    /// 从 Redis 删除缓存项。
    /// </summary>
    /// <param name="key">缓存键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        ValidateKey(key);
        cancellationToken.ThrowIfCancellationRequested();
        await _connectionMultiplexer.GetDatabase().KeyDeleteAsync(key);
    }

    /// <summary>
    /// 判断 Redis 中缓存项是否存在。
    /// </summary>
    /// <param name="key">缓存键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>存在返回 <c>true</c>。</returns>
    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        ValidateKey(key);
        cancellationToken.ThrowIfCancellationRequested();
        return await _connectionMultiplexer.GetDatabase().KeyExistsAsync(key);
    }

    /// <summary>
    /// 校验缓存键和 Redis 配置有效性。
    /// </summary>
    /// <param name="key">缓存键。</param>
    private void ValidateKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("缓存键不能为空。", nameof(key));
        }

        if (string.IsNullOrWhiteSpace(_settings.RedisConnectionString))
        {
            throw new InvalidOperationException("Redis 连接字符串未配置。");
        }
    }
}



