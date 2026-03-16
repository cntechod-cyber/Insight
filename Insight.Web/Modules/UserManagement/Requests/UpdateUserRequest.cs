namespace Insight.Web.Modules.UserManagement.Requests;

/// <summary>
/// 更新用户请求模型。
/// </summary>
public sealed class UpdateUserRequest
{
    /// <summary>
    /// 用户显示名称。
    /// </summary>
    public string? DisplayName { get; init; }

    /// <summary>
    /// 用户邮箱地址。
    /// </summary>
    public string? Email { get; init; }

    /// <summary>
    /// 用户角色集合。
    /// </summary>
    public IReadOnlyCollection<string>? Roles { get; init; }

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
}


