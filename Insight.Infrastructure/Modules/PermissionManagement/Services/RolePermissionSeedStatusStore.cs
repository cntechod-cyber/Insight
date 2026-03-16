using Insight.Application.Core.Interfaces;

namespace Insight.Infrastructure.Modules.PermissionManagement.Services;

/// <summary>
/// 角色权限种子状态存储实现。
/// </summary>
public sealed class RolePermissionSeedStatusStore : IRolePermissionSeedStatusStore
{
    /// <summary>
    /// 线程同步锁。
    /// </summary>
    private readonly Lock _lock = new();

    /// <summary>
    /// 最近一次上报的状态快照。
    /// </summary>
    private RolePermissionSeedStatusSnapshot _snapshot = new("not_started", 0, "startup_pending", 0, global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow);

    /// <summary>
    /// 获取最近一次种子执行状态快照。
    /// </summary>
    /// <returns>种子状态快照。</returns>
    public RolePermissionSeedStatusSnapshot GetSnapshot()
    {
        lock (_lock)
        {
            return _snapshot;
        }
    }

    /// <summary>
    /// 上报种子执行状态。
    /// </summary>
    /// <param name="state">状态标识。</param>
    /// <param name="addedCount">新增绑定数量。</param>
    /// <param name="reason">状态原因。</param>
    /// <param name="durationMs">执行耗时毫秒数。</param>
    public void Report(string state, int addedCount, string reason, long durationMs)
    {
        lock (_lock)
        {
            _snapshot = new RolePermissionSeedStatusSnapshot(
                string.IsNullOrWhiteSpace(state) ? "unknown" : state.Trim(),
                addedCount,
                string.IsNullOrWhiteSpace(reason) ? string.Empty : reason.Trim(),
                durationMs < 0 ? 0 : durationMs,
                global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow);
        }
    }
}



