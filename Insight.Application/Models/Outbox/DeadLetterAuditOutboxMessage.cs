namespace Insight.Application.Modules.FeatureFlags.Models.Outbox;

/// <summary>
/// 审计 Outbox 死信消息模型。
/// </summary>
/// <param name="OutboxId">Outbox 记录标识。</param>
/// <param name="EventType">事件类型。</param>
/// <param name="Payload">原始消息负载。</param>
/// <param name="PublishedAtUtc">原始发布时间（UTC）。</param>
/// <param name="FailureReason">失败原因。</param>
/// <param name="DeadLetterAtUtc">死信投递时间（UTC）。</param>
public sealed record DeadLetterAuditOutboxMessage(int OutboxId, string EventType, string Payload, DateTime PublishedAtUtc, string FailureReason, DateTime DeadLetterAtUtc);


