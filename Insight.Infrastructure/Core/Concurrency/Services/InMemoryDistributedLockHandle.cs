using Insight.Application.Core.Interfaces;

namespace Insight.Infrastructure.Core.Concurrency.Services;

/// <summary>
/// 内存分布式锁句柄。
/// </summary>
public sealed class InMemoryDistributedLockHandle : IDistributedLockHandle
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



