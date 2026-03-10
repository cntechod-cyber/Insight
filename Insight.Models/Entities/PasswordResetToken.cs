namespace Insight.Models.Entities;

/// <summary>
/// 类型定义。
/// </summary>
public class PasswordResetToken : BaseEntity
{
    /// <summary>
    /// 属性定义。
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string TokenSalt { get; set; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public DateTime ExpiresAtUtc { get; set; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public DateTime? ConsumedAtUtc { get; set; }
}
