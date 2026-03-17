using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Shared.Cache.Interfaces;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using StackExchange.Redis;
using System.Text.Json;

namespace Insight.Infrastructure.Core.Caching.Services;

/// <summary>
/// Redis 缓存服务实现。
/// </summary>
public sealed class RedisCacheService : IRedisCacheService
{
    /// <summary>
    /// 组件名称。
    /// </summary>
    private const string ComponentName = "RedisCacheService";

    /// <summary>
    /// Redis 连接复用器。
    /// </summary>
    private readonly IConnectionMultiplexer _connectionMultiplexer;

    /// <summary>
    /// 缓存提供程序配置。
    /// </summary>
    private readonly CachingProviderSettings _settings;

    /// <summary>
    /// 运行时组件健康注册表。
    /// </summary>
    private readonly IRuntimeComponentHealthRegistry? _runtimeComponentHealthRegistry;

    /// <summary>
    /// 组件恢复注册表。
    /// </summary>
    private readonly IComponentRecoveryRegistry? _componentRecoveryRegistry;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 已执行缓存操作数。
    /// </summary>
    private long _operationCount;

    /// <summary>
    /// 初始化 Redis 缓存服务实例。
    /// </summary>
    /// <param name="connectionMultiplexer">Redis 连接复用器。</param>
    /// <param name="settings">缓存配置。</param>
    /// <param name="runtimeComponentHealthRegistry">运行时组件健康注册表。</param>
    /// <param name="componentRecoveryRegistry">组件恢复注册表。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public RedisCacheService(IConnectionMultiplexer connectionMultiplexer, CachingProviderSettings settings, IRuntimeComponentHealthRegistry? runtimeComponentHealthRegistry = null, IComponentRecoveryRegistry? componentRecoveryRegistry = null, ITimeProvider? timeProvider = null)
    {
        _connectionMultiplexer = connectionMultiplexer ?? throw new ArgumentNullException(nameof(connectionMultiplexer));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry;
        _componentRecoveryRegistry = componentRecoveryRegistry;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        _componentRecoveryRegistry?.Register(new ComponentRecoveryRegistration(
            ComponentName,
            ComponentRecoveryKind.RebuildConnection,
            "Platform",
            RecoverConnectionAsync,
            VerifyConnectionAsync));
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
        DateTime startedAtUtc = _timeProvider.UtcNow;
        try
        {
            RedisValue value = await _connectionMultiplexer.GetDatabase().StringGetAsync(key);
            ReportSuccess(startedAtUtc, "get");
            if (value.IsNullOrEmpty)
            {
                return default;
            }

            return JsonSerializer.Deserialize<T>(value.ToString());
        }
        catch (Exception ex)
        {
            ReportFailure(ex);
            throw;
        }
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
        DateTime startedAtUtc = _timeProvider.UtcNow;
        try
        {
            string payload = JsonSerializer.Serialize(value);
            IDatabase database = _connectionMultiplexer.GetDatabase();
            await database.StringSetAsync(key, payload);
            if (expiry.HasValue)
            {
                await database.KeyExpireAsync(key, expiry.Value);
            }

            ReportSuccess(startedAtUtc, "set");
        }
        catch (Exception ex)
        {
            ReportFailure(ex);
            throw;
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
        DateTime startedAtUtc = _timeProvider.UtcNow;
        try
        {
            await _connectionMultiplexer.GetDatabase().KeyDeleteAsync(key);
            ReportSuccess(startedAtUtc, "remove");
        }
        catch (Exception ex)
        {
            ReportFailure(ex);
            throw;
        }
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
        DateTime startedAtUtc = _timeProvider.UtcNow;
        try
        {
            bool exists = await _connectionMultiplexer.GetDatabase().KeyExistsAsync(key);
            ReportSuccess(startedAtUtc, "exists");
            return exists;
        }
        catch (Exception ex)
        {
            ReportFailure(ex);
            throw;
        }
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

    /// <summary>
    /// 上报成功。
    /// </summary>
    /// <param name="startedAtUtc">开始时间。</param>
    /// <param name="detail">明细。</param>
    private void ReportSuccess(DateTime startedAtUtc, string detail)
    {
        long progressValue = Interlocked.Increment(ref _operationCount);
        double latencyMs = (_timeProvider.UtcNow - startedAtUtc).TotalMilliseconds;
        _runtimeComponentHealthRegistry?.ReportProgress(ComponentName, RuntimeComponentType.ExternalDependency, progressValue, _timeProvider.UtcNow, null, latencyMs, detail);
    }

    /// <summary>
    /// 上报失败。
    /// </summary>
    /// <param name="exception">异常对象。</param>
    private void ReportFailure(Exception exception)
    {
        _runtimeComponentHealthRegistry?.ReportFailure(ComponentName, RuntimeComponentType.ExternalDependency, _timeProvider.UtcNow, exception.Message);
    }

    /// <summary>
    /// 执行连接恢复。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>恢复结果描述。</returns>
    private Task<string> RecoverConnectionAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        _connectionMultiplexer.GetDatabase().Ping();
        return Task.FromResult("redis ping executed");
    }

    /// <summary>
    /// 验证连接恢复结果。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否验证成功。</returns>
    private Task<bool> VerifyConnectionAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(_connectionMultiplexer.IsConnected);
    }
}
