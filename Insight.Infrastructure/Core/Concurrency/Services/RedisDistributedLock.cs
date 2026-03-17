using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Insight.Infrastructure.Core.Concurrency.Services;

/// <summary>
/// 基于 Redis 的分布式锁实现。
/// </summary>
public sealed class RedisDistributedLock : IRedisDistributedLock
{
    /// <summary>
    /// 组件名称。
    /// </summary>
    private const string ComponentName = "RedisDistributedLock";

    /// <summary>
    /// Redis 连接复用器，用于获取数据库连接。
    /// </summary>
    private readonly IConnectionMultiplexer _connectionMultiplexer;

    /// <summary>
    /// 缓存配置选项，提供 Redis 连接配置。
    /// </summary>
    private readonly CachingProviderSettings _settings;

    /// <summary>
    /// 日志记录器，用于输出锁获取过程日志。
    /// </summary>
    private readonly ILogger<RedisDistributedLock> _logger;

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
    /// 已执行锁操作总数。
    /// </summary>
    private long _lockOperationCount;

    /// <summary>
    /// 初始化 Redis 分布式锁实例。
    /// </summary>
    /// <param name="connectionMultiplexer">Redis 连接复用器。</param>
    /// <param name="settings">缓存配置选项。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="runtimeComponentHealthRegistry">运行时组件健康注册表。</param>
    /// <param name="componentRecoveryRegistry">组件恢复注册表。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public RedisDistributedLock(IConnectionMultiplexer connectionMultiplexer, CachingProviderSettings settings, ILogger<RedisDistributedLock> logger, IRuntimeComponentHealthRegistry? runtimeComponentHealthRegistry = null, IComponentRecoveryRegistry? componentRecoveryRegistry = null, ITimeProvider? timeProvider = null)
    {
        _connectionMultiplexer = connectionMultiplexer ?? throw new ArgumentNullException(nameof(connectionMultiplexer));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
    /// 异步尝试获取指定资源的分布式锁。
    /// </summary>
    /// <param name="resource">资源标识。</param>
    /// <param name="expiry">锁租约时长。</param>
    /// <param name="waitTime">最大等待时长。</param>
    /// <param name="retryTime">重试间隔。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>分布式锁句柄。</returns>
    public async Task<IDistributedLockHandle> AcquireAsync(string resource, TimeSpan expiry, TimeSpan waitTime, TimeSpan retryTime, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(resource))
        {
            throw new ArgumentException("资源标识不能为空。", nameof(resource));
        }

        if (expiry <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(expiry), "锁租约时长必须大于零。");
        }

        if (string.IsNullOrWhiteSpace(_settings.RedisConnectionString))
        {
            throw new InvalidOperationException("Redis 连接字符串未配置。");
        }

        DateTime startedAtUtc = _timeProvider.UtcNow;
        try
        {
            TimeSpan effectiveWait = waitTime <= TimeSpan.Zero ? TimeSpan.Zero : waitTime;
            TimeSpan effectiveRetry = retryTime <= TimeSpan.Zero ? TimeSpan.FromMilliseconds(50) : retryTime;
            string lockKey = $"insight:lock:{resource}";
            string lockToken = Guid.NewGuid().ToString("N");
            IDatabase database = _connectionMultiplexer.GetDatabase();
            DateTimeOffset deadline = new DateTimeOffset(_timeProvider.UtcNow).Add(effectiveWait);

            while (true)
            {
                bool acquired = await database.StringSetAsync(lockKey, lockToken, expiry, false, When.NotExists, CommandFlags.None);
                if (acquired)
                {
                    ReportSuccess(startedAtUtc, $"lock-acquired:{resource}");
                    return new RedisDistributedLockHandle(database, lockKey, lockToken, true);
                }

                if (effectiveWait == TimeSpan.Zero)
                {
                    ReportSuccess(startedAtUtc, $"lock-missed:{resource}");
                    return new RedisDistributedLockHandle(database, lockKey, lockToken, false);
                }

                TimeSpan remaining = deadline - new DateTimeOffset(_timeProvider.UtcNow);
                if (remaining <= TimeSpan.Zero)
                {
                    ReportSuccess(startedAtUtc, $"lock-timeout:{resource}");
                    return new RedisDistributedLockHandle(database, lockKey, lockToken, false);
                }

                TimeSpan delay = remaining < effectiveRetry ? remaining : effectiveRetry;
                _logger.LogDebug("Redis 锁竞争中，资源={Resource}，延迟={DelayMs}ms。", resource, delay.TotalMilliseconds);
                await Task.Delay(delay, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _runtimeComponentHealthRegistry?.ReportFailure(ComponentName, RuntimeComponentType.ExternalDependency, _timeProvider.UtcNow, ex.Message);
            throw;
        }
    }

    /// <summary>
    /// 上报成功。
    /// </summary>
    /// <param name="startedAtUtc">开始时间。</param>
    /// <param name="detail">明细。</param>
    private void ReportSuccess(DateTime startedAtUtc, string detail)
    {
        long progressValue = Interlocked.Increment(ref _lockOperationCount);
        double latencyMs = (_timeProvider.UtcNow - startedAtUtc).TotalMilliseconds;
        _runtimeComponentHealthRegistry?.ReportProgress(ComponentName, RuntimeComponentType.ExternalDependency, progressValue, _timeProvider.UtcNow, null, latencyMs, detail);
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
        return Task.FromResult("redis lock dependency ping executed");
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
