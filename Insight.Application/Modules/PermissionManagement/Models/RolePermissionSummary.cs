namespace Insight.Application.Modules.PermissionManagement.Models;

/// <summary>
/// 角色权限摘要模型。
/// </summary>
/// <param name="RoleName">角色名称。</param>
/// <param name="PermissionNames">权限名称集合。</param>
/// <param name="UpdatedAtUtc">更新时间（UTC）。</param>
public sealed record RolePermissionSummary(string RoleName, IReadOnlyCollection<string> PermissionNames, DateTime UpdatedAtUtc);
