namespace Insight.Application.Modules.FeatureFlags.Models.Outbox;

/// <summary>
/// 审计 Outbox 消息模型。
/// </summary>
/// <param name="OutboxId">Outbox 记录标识。</param>
/// <param name="EventType">事件类型。</param>
/// <param name="Payload">消息负载。</param>
/// <param name="PublishedAtUtc">发布时间（UTC）。</param>
public sealed record AuditOutboxMessage(int OutboxId, string EventType, string Payload, DateTime PublishedAtUtc);


