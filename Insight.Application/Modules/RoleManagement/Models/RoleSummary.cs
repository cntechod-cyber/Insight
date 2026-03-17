namespace Insight.Application.Modules.RoleManagement.Models;

/// <summary>
/// 角色摘要模型，表示角色基础展示信息。
/// </summary>
public sealed record RoleSummary(string RoleName, string Status, string DataScope, string? Description, DateTime CreatedAtUtc);
