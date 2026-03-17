using Insight.Infrastructure.Modules.AuditOutbox.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.Messaging;

/// <summary>
/// 可切换审计 Outbox 消息发布器。
/// </summary>
public sealed class SwitchableAuditOutboxMessagePublisher : IAuditOutboxMessagePublisher
{
    /// <summary>
    /// 内存审计消息队列。
    /// </summary>
    private readonly InMemoryAuditOutboxMessageQueue _inMemoryAuditOutboxMessageQueue;

    /// <summary>
    /// RabbitMQ 审计消息发布器。
    /// </summary>
    private readonly IRabbitMqAuditOutboxMessagePublisher? _rabbitMqAuditOutboxMessagePublisher;

    /// <summary>
    /// 审计消息队列配置项。
    /// </summary>
    private readonly AuditMessageQueueOptions _options;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<SwitchableAuditOutboxMessagePublisher> _logger;

    /// <summary>
    /// 初始化可切换审计消息发布器实例。
    /// </summary>
    /// <param name="inMemoryAuditOutboxMessageQueue">内存审计消息队列。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="options">消息队列配置项。</param>
    /// <param name="rabbitMqAuditOutboxMessagePublisher">RabbitMQ 审计消息发布器。</param>
    public SwitchableAuditOutboxMessagePublisher(InMemoryAuditOutboxMessageQueue inMemoryAuditOutboxMessageQueue, ILogger<SwitchableAuditOutboxMessagePublisher> logger, IOptions<AuditMessageQueueOptions> options, IRabbitMqAuditOutboxMessagePublisher? rabbitMqAuditOutboxMessagePublisher = null)
    {
        _inMemoryAuditOutboxMessageQueue = inMemoryAuditOutboxMessageQueue ?? throw new ArgumentNullException(nameof(inMemoryAuditOutboxMessageQueue));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _rabbitMqAuditOutboxMessagePublisher = rabbitMqAuditOutboxMessagePublisher;
    }

    /// <summary>
    /// 发布审计 Outbox 消息。
    /// </summary>
    /// <param name="message">待发布消息。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public Task PublishAsync(AuditOutboxMessage message, CancellationToken cancellationToken = default)
    {
        if (UseRabbitMqProvider() && _rabbitMqAuditOutboxMessagePublisher != null)
        {
            return PublishWithFallbackAsync(message, cancellationToken);
        }

        if (UseRabbitMqProvider() && _rabbitMqAuditOutboxMessagePublisher == null)
        {
            _logger.LogWarning("审计消息队列配置为 RabbitMQ，但未注册 RabbitMQ 发布器，已回退到内存队列。");
        }

        return _inMemoryAuditOutboxMessageQueue.PublishAsync(message, cancellationToken);
    }

    /// <summary>
    /// 优先使用 RabbitMQ 发布，失败后自动回退到内存队列。
    /// </summary>
    /// <param name="message">待发布消息。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task PublishWithFallbackAsync(AuditOutboxMessage message, CancellationToken cancellationToken)
    {
        try
        {
            await _rabbitMqAuditOutboxMessagePublisher!.PublishAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "RabbitMQ 审计消息发布失败，已回退到内存队列。OutboxId={OutboxId}, EventType={EventType}",
                message.OutboxId,
                message.EventType);
            await _inMemoryAuditOutboxMessageQueue.PublishAsync(message, cancellationToken);
        }
    }

    /// <summary>
    /// 判断当前是否使用 RabbitMQ 提供器。
    /// </summary>
    /// <returns>是否使用 RabbitMQ。</returns>
    private bool UseRabbitMqProvider()
    {
        return string.Equals(_options.Provider, "RabbitMQ", StringComparison.OrdinalIgnoreCase);
    }
}




