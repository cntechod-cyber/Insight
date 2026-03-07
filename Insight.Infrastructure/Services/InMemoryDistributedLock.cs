using System.Collections.Concurrent;
using Insight.Application.Interfaces;

namespace Insight.Infrastructure.Services;

/// <summary>
/// 内存分布式锁实现。
/// </summary>
public class InMemoryDistributedLock : IDistributedLock
{
    /// <summary>
    /// 进程内资源锁字典。
    /// </summary>
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new(StringComparer.Ordinal);

    /// <summary>
    /// 尝试获取指定资源锁。
    /// </summary>
    /// <param name="resource">资源标识。</param>
    /// <param name="expiry">锁租约时长。</param>
    /// <param name="waitTime">最大等待时长。</param>
    /// <param name="retryTime">重试间隔。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>锁句柄。</returns>
    public async Task<IDistributedLockHandle> AcquireAsync(
        string resource,
        TimeSpan expiry,
        TimeSpan waitTime,
        TimeSpan retryTime,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(resource))
        {
            throw new ArgumentException("资源标识不能为空。", nameof(resource));
        }

        TimeSpan effectiveWait = waitTime <= TimeSpan.Zero ? TimeSpan.Zero : waitTime;
        SemaphoreSlim semaphore = Locks.GetOrAdd(resource, _ => new SemaphoreSlim(1, 1));
        bool acquired = await semaphore.WaitAsync(effectiveWait, cancellationToken);
        return new InMemoryDistributedLockHandle(semaphore, acquired);
    }

    private sealed class InMemoryDistributedLockHandle : IDistributedLockHandle
    {
        /// <summary>
        /// 信号量实例。
        /// </summary>
        private readonly SemaphoreSlim _semaphore;

        /// <summary>
        /// 释放状态标识。
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// 初始化锁句柄实例。
        /// </summary>
        /// <param name="semaphore">信号量实例。</param>
        /// <param name="isAcquired">是否获取成功。</param>
        public InMemoryDistributedLockHandle(SemaphoreSlim semaphore, bool isAcquired)
        {
            _semaphore = semaphore;
            IsAcquired = isAcquired;
        }

        /// <summary>
        /// 是否成功获取到锁。
        /// </summary>
        public bool IsAcquired { get; }

        /// <summary>
        /// 释放锁句柄。
        /// </summary>
        /// <returns>表示异步操作的值任务。</returns>
        public ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return ValueTask.CompletedTask;
            }

            _disposed = true;
            if (IsAcquired)
            {
                _semaphore.Release();
            }

            return ValueTask.CompletedTask;
        }
    }
}
