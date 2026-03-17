namespace Insight.Models.Entities;

/// <summary>
/// 管理员密钥实体。
/// </summary>
public class AdminKey : BaseEntity
{
    /// <summary>
    /// 密钥哈希值。
    /// </summary>
    public string KeyHash { get; set; } = string.Empty;

    /// <summary>
    /// 密钥盐值。
    /// </summary>
    public string Salt { get; set; } = string.Empty;

    /// <summary>
    /// 过期时间（UTC）。
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// 是否已撤销。
    /// </summary>
    public bool IsRevoked { get; set; }

    /// <summary>
    /// 撤销时间（UTC）。
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// 撤销人标识。
    /// </summary>
    public string? RevokedBy { get; set; }
}
