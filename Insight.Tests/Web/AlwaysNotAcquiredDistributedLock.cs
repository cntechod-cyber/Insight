using Insight.Application.Interfaces;

namespace Insight.Tests.Web;

/// <summary>
/// 始终返回未获取状态的分布式锁实现。
/// </summary>
internal sealed class AlwaysNotAcquiredDistributedLock : IDistributedLock
{
    /// <summary>
    /// 返回未获取锁的句柄。
    /// </summary>
    /// <param name="resource">资源标识。</param>
    /// <param name="expiry">锁租约时长。</param>
    /// <param name="waitTime">最大等待时长。</param>
    /// <param name="retryTime">重试间隔。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>未获取锁的句柄。</returns>
    public Task<IDistributedLockHandle> AcquireAsync(
        string resource,
        TimeSpan expiry,
        TimeSpan waitTime,
        TimeSpan retryTime,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IDistributedLockHandle>(new NotAcquiredDistributedLockHandle());
    }
}
