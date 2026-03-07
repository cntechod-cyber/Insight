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
}
