namespace Insight.Application.Modules.FeatureFlags.Models.Outbox;

/// <summary>
/// 审计 Outbox 发布事件。
/// </summary>
/// <param name="outboxId">Outbox 记录标识。</param>
/// <param name="eventType">事件类型。</param>
/// <param name="payload">事件负载。</param>
/// <param name="processedAtUtc">处理完成时间（UTC）。</param>
public sealed record AuditOutboxPublishedEvent(int OutboxId, string EventType, string Payload, DateTime ProcessedAtUtc);


