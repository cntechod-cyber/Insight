namespace Insight.Application.Modules.AuditOutbox.Interfaces;

/// <summary>
/// 审计 Outbox 写入器接口。
/// </summary>
public interface IAuditOutboxWriter
{
    /// <summary>
    /// 异步写入待处理审计事件。
    /// </summary>
    /// <param name="eventType">事件类型。</param>
    /// <param name="payload">事件负载。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    Task WriteAsync(string eventType, string payload, CancellationToken cancellationToken = default);
}


