namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 分布式锁句柄接口。
/// </summary>
public interface IDistributedLockHandle : IAsyncDisposable
{
    /// <summary>
    /// 是否成功获取到锁。
    /// </summary>
    bool IsAcquired { get; }
}


