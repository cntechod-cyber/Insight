using Insight.Application.Interfaces;
using Insight.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Insight.Infrastructure.Services;

public sealed class RedisDistributedLock : IRedisDistributedLock
{
    private readonly IConnectionMultiplexer _connectionMultiplexer;
    private readonly CachingProviderSettings _settings;
    private readonly ILogger<RedisDistributedLock> _logger;

    public RedisDistributedLock(IConnectionMultiplexer connectionMultiplexer, CachingProviderSettings settings, ILogger<RedisDistributedLock> logger)
    {
        _connectionMultiplexer = connectionMultiplexer ?? throw new ArgumentNullException(nameof(connectionMultiplexer));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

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
        DateTimeOffset deadline = DateTimeOffset.UtcNow.Add(effectiveWait);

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

            TimeSpan remaining = deadline - DateTimeOffset.UtcNow;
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
