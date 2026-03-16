using Insight.Application.Modules.FeatureFlags.Models.Outbox;
using Insight.Shared.Events.Interfaces;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.EventHandlers;

/// <summary>
/// 审计 Outbox 发布事件处理器。
/// </summary>
public class AuditOutboxPublishedEventHandler : IEventHandler<AuditOutboxPublishedEvent>
{
    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<AuditOutboxPublishedEventHandler> _logger;

    /// <summary>
    /// 初始化审计 Outbox 发布事件处理器实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    public AuditOutboxPublishedEventHandler(ILogger<AuditOutboxPublishedEventHandler> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 处理审计 Outbox 发布事件并记录发布日志。
    /// </summary>
    /// <param name="event">审计 Outbox 发布事件。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public Task HandleAsync(AuditOutboxPublishedEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Audit outbox published. OutboxId={OutboxId}, EventType={EventType}, ProcessedAt={ProcessedAtUtc}",
            @event.OutboxId,
            @event.EventType,
            @event.ProcessedAtUtc);

        return Task.CompletedTask;
    }
}




