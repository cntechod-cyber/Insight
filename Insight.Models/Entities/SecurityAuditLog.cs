namespace Insight.Models.Entities;

/// <summary>
/// 安全审计日志实体。
/// </summary>
public class SecurityAuditLog : BaseEntity
{
    /// <summary>
    /// 对应 Outbox 记录标识。
    /// </summary>
    public int OutboxId { get; set; }

    /// <summary>
    /// 事件类型。
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// 事件负载。
    /// </summary>
    public string Payload { get; set; } = string.Empty;

    /// <summary>
    /// 记录时间（UTC）。
    /// </summary>
    public DateTime LoggedAtUtc { get; set; }

    /// <summary>
    /// 当前事件负载的哈希摘要。
    /// </summary>
    public string PayloadHash { get; set; } = string.Empty;

    /// <summary>
    /// 前一条审计记录的链式哈希。
    /// </summary>
    public string PreviousChainHash { get; set; } = string.Empty;

    /// <summary>
    /// 当前审计记录的链式哈希。
    /// </summary>
    public string ChainHash { get; set; } = string.Empty;

    /// <summary>
    /// 当前审计记录的签名摘要。
    /// </summary>
    public string Signature { get; set; } = string.Empty;

    /// <summary>
    /// 签名算法标识。
    /// </summary>
    public string SignatureAlgorithm { get; set; } = "SHA256";
}
