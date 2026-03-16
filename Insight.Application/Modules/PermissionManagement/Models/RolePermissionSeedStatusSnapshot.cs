namespace Insight.Application.Modules.PermissionManagement.Models;

/// <summary>
/// 角色权限种子状态快照。
/// </summary>
/// <param name="State">种子执行状态。</param>
/// <param name="AddedCount">新增绑定数量。</param>
/// <param name="Reason">状态原因。</param>
/// <param name="DurationMs">执行耗时毫秒数。</param>
/// <param name="UpdatedAtUtc">状态更新时间（UTC）。</param>
public readonly record struct RolePermissionSeedStatusSnapshot(string State, int AddedCount, string Reason, long DurationMs, DateTime UpdatedAtUtc);


