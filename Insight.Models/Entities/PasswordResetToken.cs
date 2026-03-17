namespace Insight.Models.Entities;

/// <summary>
/// 密码重置令牌实体。
/// </summary>
public class PasswordResetToken : BaseEntity
{
    /// <summary>
    /// 用户标识。
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// 令牌哈希。
    /// </summary>
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>
    /// 令牌盐值。
    /// </summary>
    public string TokenSalt { get; set; } = string.Empty;

    /// <summary>
    /// 过期时间（UTC）。
    /// </summary>
    public DateTime ExpiresAtUtc { get; set; }

    /// <summary>
    /// 使用时间（UTC）。
    /// </summary>
    public DateTime? ConsumedAtUtc { get; set; }
}
