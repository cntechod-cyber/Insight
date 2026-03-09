namespace Insight.Application.Modules.PermissionManagement.Models;

/// <summary>
/// 用户最终权限摘要模型。
/// </summary>
/// <param name="UserId">用户标识。</param>
/// <param name="Roles">用户角色集合。</param>
/// <param name="PermissionNames">聚合后的权限名称集合。</param>
/// <param name="GeneratedAtUtc">摘要生成时间（UTC）。</param>
public sealed record UserEffectivePermissionSummary(string UserId, IReadOnlyCollection<string> Roles, IReadOnlyCollection<string> PermissionNames, DateTime GeneratedAtUtc);
