namespace Insight.Models.Entities;

/// <summary>
/// 系统恢复令牌实体。
/// </summary>
public class RecoveryToken : BaseEntity
{
    /// <summary>
    /// 恢复令牌哈希值。
    /// </summary>
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>
    /// 过期时间（UTC）。
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// 消费时间（UTC）。
    /// </summary>
    public DateTime? ConsumedAt { get; set; }

    /// <summary>
    /// 消费人标识。
    /// </summary>
    public string? ConsumedBy { get; set; }
}
