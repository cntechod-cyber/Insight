namespace Insight.Application.Modules.UserManagement.Models;

/// <summary>
/// 导入用户明细。
/// </summary>
/// <param name="UserId">用户账号标识。</param>
/// <param name="DisplayName">显示名称。</param>
/// <param name="Email">邮箱。</param>
/// <param name="Roles">角色集合。</param>
/// <param name="PhoneNumber">手机号。</param>
/// <param name="AvatarUrl">头像地址。</param>
/// <param name="DepartmentId">部门标识。</param>
/// <param name="Password">初始密码。</param>
public sealed record ImportUserItem(
    string UserId,
    string DisplayName,
    string Email,
    IReadOnlyCollection<string> Roles,
    string? PhoneNumber,
    string? AvatarUrl,
    int? DepartmentId,
    string? Password);
