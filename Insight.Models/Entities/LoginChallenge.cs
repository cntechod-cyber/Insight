namespace Insight.Models.Entities;

/// <summary>
/// 登录挑战实体。
/// </summary>
public class LoginChallenge : BaseEntity
{
    /// <summary>
    /// 用户标识。
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// 挑战令牌哈希。
    /// </summary>
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>
    /// 验证码哈希。
    /// </summary>
    public string CodeHash { get; set; } = string.Empty;

    /// <summary>
    /// 过期时间（UTC）。
    /// </summary>
    public DateTime ExpiresAtUtc { get; set; }

    /// <summary>
    /// 使用时间（UTC）。
    /// </summary>
    public DateTime? ConsumedAtUtc { get; set; }
}
