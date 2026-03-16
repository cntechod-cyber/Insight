namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 分布式锁接口。
/// </summary>
public interface IDistributedLock
{
    /// <summary>
    /// 尝试获取指定资源锁。
    /// </summary>
    /// <param name="resource">资源标识。</param>
    /// <param name="expiry">锁租约时长。</param>
    /// <param name="waitTime">最大等待时长。</param>
    /// <param name="retryTime">重试间隔。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>锁句柄。</returns>
    Task<IDistributedLockHandle> AcquireAsync(
        string resource,
        TimeSpan expiry,
        TimeSpan waitTime,
        TimeSpan retryTime,
        CancellationToken cancellationToken = default);
}


