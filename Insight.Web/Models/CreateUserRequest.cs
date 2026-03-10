namespace Insight.Web.Models;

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

    public string? PhoneNumber { get; init; }

    public string? AvatarUrl { get; init; }

    public int? DepartmentId { get; init; }

    public string? Password { get; init; }
}
