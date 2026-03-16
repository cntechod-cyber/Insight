using Insight.Application.Modules.FeatureFlags.Models.Outbox;

namespace Insight.Application.Modules.AuditOutbox.Interfaces;

/// <summary>
/// 审计 Outbox 消息发布器接口。
/// </summary>
public interface IAuditOutboxMessagePublisher
{
    /// <summary>
    /// 发布审计 Outbox 消息。
    /// </summary>
    /// <param name="message">待发布消息。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    Task PublishAsync(AuditOutboxMessage message, CancellationToken cancellationToken = default);
}



