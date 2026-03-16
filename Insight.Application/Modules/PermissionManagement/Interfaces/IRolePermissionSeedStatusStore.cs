namespace Insight.Application.Modules.PermissionManagement.Interfaces;

/// <summary>
/// 角色权限种子状态存储接口。
/// </summary>
public interface IRolePermissionSeedStatusStore
{
    /// <summary>
    /// 获取最近一次种子执行状态快照。
    /// </summary>
    /// <returns>种子状态快照。</returns>
    RolePermissionSeedStatusSnapshot GetSnapshot();

    /// <summary>
    /// 上报种子执行状态。
    /// </summary>
    /// <param name="state">状态标识。</param>
    /// <param name="addedCount">新增绑定数量。</param>
    /// <param name="reason">状态原因。</param>
    /// <param name="durationMs">执行耗时毫秒数。</param>
    void Report(string state, int addedCount, string reason, long durationMs);
}


