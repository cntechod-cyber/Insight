using Insight.Application.Core.Interfaces;

namespace Insight.Tests.Web;

/// <summary>
/// 未获取锁的测试句柄。
/// </summary>
internal sealed class NotAcquiredDistributedLockHandle : IDistributedLockHandle
{
    /// <summary>
    /// 是否获取成功。
    /// </summary>
    public bool IsAcquired => false;

    /// <summary>
    /// 释放资源。
    /// </summary>
    /// <returns>表示异步释放操作。</returns>
    public ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }
}


