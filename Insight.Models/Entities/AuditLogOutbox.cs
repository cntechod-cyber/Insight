using Insight.Models.Enums;

namespace Insight.Models.Entities;

/// <summary>
/// 审计日志 Outbox 实体。
/// </summary>
public class AuditLogOutbox : BaseEntity
{
    /// <summary>
    /// 事件类型。
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// 事件负载。
    /// </summary>
    public string Payload { get; set; } = string.Empty;

    /// <summary>
    /// 创建时间（UTC）。
    /// </summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// 处理完成时间（UTC）。
    /// </summary>
    public DateTime? ProcessedAtUtc { get; set; }

    /// <summary>
    /// Outbox 状态。
    /// </summary>
    public OutboxStatus Status { get; set; } = OutboxStatus.Pending;

    /// <summary>
    /// 已重试次数。
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// 最后一次错误信息。
    /// </summary>
    public string? LastError { get; set; }
}
