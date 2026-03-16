using Insight.Application.Core.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Insight.Infrastructure.Core.Concurrency.Services;

/// <summary>
/// 基于 Redis 的分布式锁实现。
/// </summary>
public sealed class RedisDistributedLock : IRedisDistributedLock
{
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
    /// 初始化 Redis 分布式锁实例。
    /// </summary>
    /// <param name="connectionMultiplexer">Redis 连接复用器。</param>
    /// <param name="settings">缓存配置选项。</param>
    /// <param name="logger">日志记录器。</param>
    public RedisDistributedLock(IConnectionMultiplexer connectionMultiplexer, CachingProviderSettings settings, ILogger<RedisDistributedLock> logger)
    {
        _connectionMultiplexer = connectionMultiplexer ?? throw new ArgumentNullException(nameof(connectionMultiplexer));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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

        TimeSpan effectiveWait = waitTime <= TimeSpan.Zero ? TimeSpan.Zero : waitTime;
        TimeSpan effectiveRetry = retryTime <= TimeSpan.Zero ? TimeSpan.FromMilliseconds(50) : retryTime;
        string lockKey = $"insight:lock:{resource}";
        string lockToken = Guid.NewGuid().ToString("N");
        IDatabase database = _connectionMultiplexer.GetDatabase();
        DateTimeOffset deadline = new DateTimeOffset(global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow).Add(effectiveWait);

        while (true)
        {
            bool acquired = await database.StringSetAsync(lockKey, lockToken, expiry, false, When.NotExists, CommandFlags.None);
            if (acquired)
            {
                return new RedisDistributedLockHandle(database, lockKey, lockToken, true);
            }

            if (effectiveWait == TimeSpan.Zero)
            {
                return new RedisDistributedLockHandle(database, lockKey, lockToken, false);
            }

            TimeSpan remaining = deadline - new DateTimeOffset(global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow);
            if (remaining <= TimeSpan.Zero)
            {
                return new RedisDistributedLockHandle(database, lockKey, lockToken, false);
            }

            TimeSpan delay = remaining < effectiveRetry ? remaining : effectiveRetry;
            _logger.LogDebug("Redis 锁竞争中，资源={Resource}，延迟={DelayMs}ms。", resource, delay.TotalMilliseconds);
            await Task.Delay(delay, cancellationToken);
        }
    }
}



