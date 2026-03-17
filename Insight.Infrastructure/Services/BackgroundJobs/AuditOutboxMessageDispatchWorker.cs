using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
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
    /// 运行时组件健康注册表。
    /// </summary>
    private readonly IRuntimeComponentHealthRegistry? _runtimeComponentHealthRegistry;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 已分发消息总数。
    /// </summary>
    private long _dispatchedCount;

    /// <summary>
    /// 初始化审计 Outbox 消息分发工作服务实例。
    /// </summary>
    /// <param name="auditOutboxMessageConsumer">审计 Outbox 消息消费者。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="runtimeComponentHealthRegistry">运行时组件健康注册表。</param>
    /// <param name="componentRecoveryRegistry">组件恢复注册表。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public AuditOutboxMessageDispatchWorker(IAuditOutboxMessageConsumer auditOutboxMessageConsumer, ILogger<AuditOutboxMessageDispatchWorker> logger, IRuntimeComponentHealthRegistry? runtimeComponentHealthRegistry = null, IComponentRecoveryRegistry? componentRecoveryRegistry = null, ITimeProvider? timeProvider = null)
    {
        _auditOutboxMessageConsumer = auditOutboxMessageConsumer ?? throw new ArgumentNullException(nameof(auditOutboxMessageConsumer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        componentRecoveryRegistry?.Register(new ComponentRecoveryRegistration(
            "AuditOutboxMessageDispatchWorker",
            ComponentRecoveryKind.RecoverConsumer,
            "Platform",
            _ => Task.FromResult("audit outbox consumer recovery requested"),
            _ => Task.FromResult(true)));
    }

    /// <summary>
    /// 持续消费并分发审计 Outbox 消息。
    /// </summary>
    /// <param name="stoppingToken">停止令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _runtimeComponentHealthRegistry?.ReportHeartbeat("AuditOutboxMessageDispatchWorker", RuntimeComponentType.BackgroundWorker, _timeProvider.UtcNow, "consumer-started");
        await foreach (AuditOutboxMessage message in _auditOutboxMessageConsumer.ConsumeAsync(stoppingToken))
        {
            long progressValue = Interlocked.Increment(ref _dispatchedCount);
            _runtimeComponentHealthRegistry?.ReportProgress("AuditOutboxMessageDispatchWorker", RuntimeComponentType.BackgroundWorker, progressValue, _timeProvider.UtcNow, null, null, "consumer-dispatched");
            _logger.LogInformation(
                "Audit outbox message dispatched. OutboxId={OutboxId}, EventType={EventType}, PublishedAt={PublishedAtUtc}",
                message.OutboxId,
                message.EventType,
                message.PublishedAtUtc);
        }
    }
}
