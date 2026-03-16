using Insight.Application.Core.Interfaces;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 基础设施测试用分布式锁句柄。
/// </summary>
internal sealed class TestDistributedLockHandle : IDistributedLockHandle
{
    /// <summary>
    /// 初始化测试锁句柄。
    /// </summary>
    /// <param name="isAcquired">是否获取成功。</param>
    public TestDistributedLockHandle(bool isAcquired)
    {
        IsAcquired = isAcquired;
    }

    /// <summary>
    /// 是否获取成功。
    /// </summary>
    public bool IsAcquired { get; }

    /// <summary>
    /// 释放资源。
    /// </summary>
    /// <returns>表示异步释放操作。</returns>
    public ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }
}


