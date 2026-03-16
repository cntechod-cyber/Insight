using Insight.Application.Core.Interfaces;
using System.Collections.Concurrent;

namespace Insight.Infrastructure.Core.Concurrency.Services;

/// <summary>
/// 内存分布式锁实现。
/// </summary>
public class InMemoryDistributedLock : IDistributedLock
{
    /// <summary>
    /// 进程内资源锁字典。
    /// </summary>
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.Ordinal);

    /// <summary>
    /// 尝试获取指定资源锁。
    /// </summary>
    /// <param name="resource">资源标识。</param>
    /// <param name="expiry">锁租约时长。</param>
    /// <param name="waitTime">最大等待时长。</param>
    /// <param name="retryTime">重试间隔。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>锁句柄。</returns>
    public async Task<IDistributedLockHandle> AcquireAsync(string resource, TimeSpan expiry, TimeSpan waitTime, TimeSpan retryTime, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(resource))
        {
            throw new ArgumentException("资源标识不能为空。", nameof(resource));
        }

        TimeSpan effectiveWait = waitTime <= TimeSpan.Zero ? TimeSpan.Zero : waitTime;
        SemaphoreSlim semaphore = _locks.GetOrAdd(resource, _ => new SemaphoreSlim(1, 1));
        bool acquired = await semaphore.WaitAsync(effectiveWait, cancellationToken);
        return new InMemoryDistributedLockHandle(semaphore, acquired);
    }
}



