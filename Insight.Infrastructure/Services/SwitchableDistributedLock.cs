using Insight.Application.Interfaces;
using Insight.Infrastructure.Options;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Services;

/// <summary>
/// 可切换分布式锁适配服务。
/// </summary>
public class SwitchableDistributedLock : IDistributedLock
{
    /// <summary>
    /// 内存锁实现。
    /// </summary>
    private readonly InMemoryDistributedLock _memoryDistributedLock;

    /// <summary>
    /// Redis 锁实现。
    /// </summary>
    private readonly IRedisDistributedLock? _redisDistributedLock;

    /// <summary>
    /// 缓存提供程序设置。
    /// </summary>
    private readonly CachingProviderSettings _settings;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<SwitchableDistributedLock> _logger;

    /// <summary>
    /// 初始化可切换分布式锁适配服务实例。
    /// </summary>
    /// <param name="memoryDistributedLock">内存锁实现。</param>
    /// <param name="settings">缓存提供程序设置。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="redisDistributedLock">Redis 锁实现。</param>
    public SwitchableDistributedLock(
        InMemoryDistributedLock memoryDistributedLock,
        CachingProviderSettings settings,
        ILogger<SwitchableDistributedLock> logger,
        IRedisDistributedLock? redisDistributedLock = null)
    {
        _memoryDistributedLock = memoryDistributedLock ?? throw new ArgumentNullException(nameof(memoryDistributedLock));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _redisDistributedLock = redisDistributedLock;
    }

    /// <summary>
    /// 尝试获取指定资源锁。
    /// </summary>
    /// <param name="resource">资源标识。</param>
    /// <param name="expiry">锁租约时长。</param>
    /// <param name="waitTime">最大等待时长。</param>
    /// <param name="retryTime">重试间隔。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>锁句柄。</returns>
    public Task<IDistributedLockHandle> AcquireAsync(
        string resource,
        TimeSpan expiry,
        TimeSpan waitTime,
        TimeSpan retryTime,
        CancellationToken cancellationToken = default)
    {
        if (UseRedisProvider() && _redisDistributedLock != null)
        {
            return _redisDistributedLock.AcquireAsync(resource, expiry, waitTime, retryTime, cancellationToken);
        }

        if (UseRedisProvider() && _redisDistributedLock == null)
        {
            _logger.LogWarning("缓存提供程序配置为 Redis，但未注册 Redis 锁实现，已回退到内存锁。");
        }

        return _memoryDistributedLock.AcquireAsync(resource, expiry, waitTime, retryTime, cancellationToken);
    }

    private bool UseRedisProvider()
    {
        return string.Equals(_settings.Provider, "Redis", StringComparison.OrdinalIgnoreCase);
    }
}
