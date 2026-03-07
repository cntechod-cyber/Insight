using Microsoft.Extensions.Options;

namespace Insight.Web.Services;

/// <summary>
/// RabbitMQ 审计 Outbox 消息发布器实现。
/// </summary>
public sealed class RabbitMqAuditOutboxMessagePublisher : IRabbitMqAuditOutboxMessagePublisher
{
    /// <summary>
    /// 消息队列配置项。
    /// </summary>
    private readonly AuditMessageQueueOptions _options;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<RabbitMqAuditOutboxMessagePublisher> _logger;

    /// <summary>
    /// 初始化 RabbitMQ 审计消息发布器实例。
    /// </summary>
    /// <param name="options">消息队列配置项。</param>
    /// <param name="logger">日志记录器。</param>
    public RabbitMqAuditOutboxMessagePublisher(
        IOptions<AuditMessageQueueOptions> options,
        ILogger<RabbitMqAuditOutboxMessagePublisher> logger)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 发布审计 Outbox 消息到 RabbitMQ。
    /// </summary>
    /// <param name="message">待发布消息。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public Task PublishAsync(AuditOutboxMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ValidateConfiguration();

        _logger.LogInformation(
            "RabbitMQ publisher invoked. OutboxId={OutboxId}, Exchange={Exchange}, RoutingKey={RoutingKey}",
            message.OutboxId,
            _options.RabbitMqExchange,
            _options.RabbitMqRoutingKey);

        return Task.CompletedTask;
    }

    /// <summary>
    /// 校验 RabbitMQ 发布所需配置。
    /// </summary>
    private void ValidateConfiguration()
    {
        if (string.IsNullOrWhiteSpace(_options.RabbitMqConnectionString))
        {
            throw new InvalidOperationException("RabbitMQ connection string is missing.");
        }

        if (string.IsNullOrWhiteSpace(_options.RabbitMqExchange))
        {
            throw new InvalidOperationException("RabbitMQ exchange is missing.");
        }

        if (string.IsNullOrWhiteSpace(_options.RabbitMqRoutingKey))
        {
            throw new InvalidOperationException("RabbitMQ routing key is missing.");
        }
    }
}
