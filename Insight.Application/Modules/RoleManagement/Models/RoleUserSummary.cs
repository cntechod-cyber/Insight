namespace Insight.Application.Modules.RoleManagement.Models;

/// <summary>
/// 角色用户摘要模型。
/// </summary>
/// <param name="UserId">用户标识。</param>
/// <param name="DisplayName">显示名称。</param>
/// <param name="Email">邮箱地址。</param>
/// <param name="Status">用户状态。</param>
/// <param name="Roles">角色集合。</param>
/// <param name="CreatedAtUtc">用户创建时间（UTC）。</param>
public sealed record RoleUserSummary(
    string UserId,
    string DisplayName,
    string Email,
    string Status,
    IReadOnlyCollection<string> Roles,
    DateTime CreatedAtUtc);
