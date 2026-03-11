namespace Insight.Models.Entities;

/// <summary>
/// 用户会话实体。
/// </summary>
public class UserSession : BaseEntity
{
    /// <summary>
    /// 用户标识。
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// 会话令牌哈希。
    /// </summary>
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>
    /// 会话令牌盐值。
    /// </summary>
    public string TokenSalt { get; set; } = string.Empty;

    /// <summary>
    /// 会话过期时间（UTC）。
    /// </summary>
    public DateTime ExpiresAtUtc { get; set; }

    /// <summary>
    /// 会话撤销时间（UTC）。
    /// </summary>
    public DateTime? RevokedAtUtc { get; set; }

    /// <summary>
    /// 客户端 User-Agent。
    /// </summary>
    public string? UserAgent { get; set; }

    /// <summary>
    /// 客户端 IP 地址。
    /// </summary>
    public string? ClientIp { get; set; }

    /// <summary>
    /// 会话权限版本。
    /// </summary>
    public string SessionVersion { get; set; } = string.Empty;
}
