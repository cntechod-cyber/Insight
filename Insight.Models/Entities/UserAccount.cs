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
    /// 角色集合序列化字符串。
    /// </summary>
    public string Roles { get; set; } = string.Empty;

    /// <summary>
    /// 用户状态。
    /// </summary>
    public UserStatus Status { get; set; } = UserStatus.Active;
}
