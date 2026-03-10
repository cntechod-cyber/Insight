using Insight.Models.Enums;

namespace Insight.Models.Entities;

/// <summary>
/// 用户账户实体。
/// </summary>
public class UserAccount : BaseEntity
{
    /// <summary>
    /// 用户标识。
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// 显示名称。
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// 邮箱地址。
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? PhoneNumber { get; set; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? AvatarUrl { get; set; }

    /// <summary>
    /// 角色集合序列化字符串。
    /// </summary>
    public string Roles { get; set; } = string.Empty;

    /// <summary>
    /// 用户状态。
    /// </summary>
    public UserStatus Status { get; set; } = UserStatus.Active;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? PasswordHash { get; set; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? PasswordSalt { get; set; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public int FailedLoginCount { get; set; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public DateTime? LockedUntilUtc { get; set; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public DateTime? LastLoginAtUtc { get; set; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public int? DepartmentId { get; set; }
}
