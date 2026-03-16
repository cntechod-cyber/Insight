namespace Insight.Web.Modules.UserManagement.Requests;

/// <summary>
/// 创建用户请求模型。
/// </summary>
public sealed class CreateUserRequest
{
    /// <summary>
    /// 用户标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 显示名称。
    /// </summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// 邮箱地址。
    /// </summary>
    public string Email { get; init; } = string.Empty;

    /// <summary>
    /// 角色集合。
    /// </summary>
    public IReadOnlyCollection<string> Roles { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 用户手机号。
    /// </summary>
    public string? PhoneNumber { get; init; }

    /// <summary>
    /// 用户头像地址。
    /// </summary>
    public string? AvatarUrl { get; init; }

    /// <summary>
    /// 部门标识。
    /// </summary>
    public int? DepartmentId { get; init; }

    /// <summary>
    /// 初始密码。
    /// </summary>
    public string? Password { get; init; }
}


