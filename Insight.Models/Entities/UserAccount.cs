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
    /// 手机号。
    /// </summary>
    public string? PhoneNumber { get; set; }

    /// <summary>
    /// 头像地址。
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
    /// 密码哈希。
    /// </summary>
    public string? PasswordHash { get; set; }

    /// <summary>
    /// 密码盐值。
    /// </summary>
    public string? PasswordSalt { get; set; }

    /// <summary>
    /// 登录失败次数。
    /// </summary>
    public int FailedLoginCount { get; set; }

    /// <summary>
    /// 锁定截止时间（UTC）。
    /// </summary>
    public DateTime? LockedUntilUtc { get; set; }

    /// <summary>
    /// 上次登录时间（UTC）。
    /// </summary>
    public DateTime? LastLoginAtUtc { get; set; }

    /// <summary>
    /// 部门标识。
    /// </summary>
    public int? DepartmentId { get; set; }
}
