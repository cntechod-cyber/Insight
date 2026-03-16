using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models.Outbox;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.BackgroundJobs;

/// <summary>
/// 审计 Outbox 消息分发后台工作服务。
/// </summary>
public sealed class AuditOutboxMessageDispatchWorker : BackgroundService
{
    /// <summary>
    /// 审计 Outbox 消息消费者。
    /// </summary>
    private readonly IAuditOutboxMessageConsumer _auditOutboxMessageConsumer;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<AuditOutboxMessageDispatchWorker> _logger;

    /// <summary>
    /// 初始化审计 Outbox 消息分发工作服务实例。
    /// </summary>
    /// <param name="auditOutboxMessageConsumer">审计 Outbox 消息消费者。</param>
    /// <param name="logger">日志记录器。</param>
    public AuditOutboxMessageDispatchWorker(IAuditOutboxMessageConsumer auditOutboxMessageConsumer, ILogger<AuditOutboxMessageDispatchWorker> logger)
    {
        _auditOutboxMessageConsumer = auditOutboxMessageConsumer ?? throw new ArgumentNullException(nameof(auditOutboxMessageConsumer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 持续消费并分发审计 Outbox 消息。
    /// </summary>
    /// <param name="stoppingToken">停止令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (AuditOutboxMessage message in _auditOutboxMessageConsumer.ConsumeAsync(stoppingToken))
        {
            _logger.LogInformation(
                "Audit outbox message dispatched. OutboxId={OutboxId}, EventType={EventType}, PublishedAt={PublishedAtUtc}",
                message.OutboxId,
                message.EventType,
                message.PublishedAtUtc);
        }
    }
}




