using Insight.Application.Modules.FeatureFlags.Models.Outbox;

namespace Insight.Application.Modules.AuditOutbox.Interfaces;

/// <summary>
/// 审计 Outbox 消息消费者接口。
/// </summary>
public interface IAuditOutboxMessageConsumer
{
    /// <summary>
    /// 持续消费审计 Outbox 消息流。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>异步消息序列。</returns>
    IAsyncEnumerable<AuditOutboxMessage> ConsumeAsync(CancellationToken cancellationToken = default);
}



