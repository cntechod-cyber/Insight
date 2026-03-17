using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Infrastructure.Modules.AuditOutbox.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Models;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.Messaging;

/// <summary>
/// RabbitMQ 审计 Outbox 消息发布器实现。
/// </summary>
public sealed class RabbitMqAuditOutboxMessagePublisher : IRabbitMqAuditOutboxMessagePublisher
{
    /// <summary>
    /// 组件名称。
    /// </summary>
    private const string ComponentName = "RabbitMqAuditOutboxMessagePublisher";

    /// <summary>
    /// RabbitMQ 发布执行器。
    /// </summary>
    private readonly IRabbitMqPublishExecutor _publishExecutor;

    /// <summary>
    /// 消息队列配置项。
    /// </summary>
    private readonly AuditMessageQueueOptions _options;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<RabbitMqAuditOutboxMessagePublisher> _logger;

    /// <summary>
    /// 发布遥测记录器。
    /// </summary>
    private readonly IRabbitMqPublisherTelemetry _telemetry;

    /// <summary>
    /// 运行时组件健康注册表。
    /// </summary>
    private readonly IRuntimeComponentHealthRegistry? _runtimeComponentHealthRegistry;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 已发布消息总数。
    /// </summary>
    private long _publishedCount;

    /// <summary>
    /// 缁勪欢鎭㈠娉ㄥ唽琛ㄣ€?
    /// </summary>
    private readonly IComponentRecoveryRegistry? _componentRecoveryRegistry;

    /// <summary>
    /// 初始化 RabbitMQ 审计消息发布器实例。
    /// </summary>
    /// <param name="publishExecutor">RabbitMQ 发布执行器。</param>
    /// <param name="options">消息队列配置项。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="telemetry">发布遥测记录器。</param>
    /// <param name="runtimeComponentHealthRegistry">运行时组件健康注册表。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public RabbitMqAuditOutboxMessagePublisher(IRabbitMqPublishExecutor publishExecutor, IOptions<AuditMessageQueueOptions> options, ILogger<RabbitMqAuditOutboxMessagePublisher> logger, IRabbitMqPublisherTelemetry telemetry, IRuntimeComponentHealthRegistry? runtimeComponentHealthRegistry = null, ITimeProvider? timeProvider = null, IComponentRecoveryRegistry? componentRecoveryRegistry = null)
    {
        _publishExecutor = publishExecutor ?? throw new ArgumentNullException(nameof(publishExecutor));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _telemetry = telemetry ?? throw new ArgumentNullException(nameof(telemetry));
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        _componentRecoveryRegistry = componentRecoveryRegistry;
        _componentRecoveryRegistry?.Register(new ComponentRecoveryRegistration(
            ComponentName,
            ComponentRecoveryKind.RebuildConnection,
            "Platform",
            RecoverPublisherAsync,
            VerifyPublisherAsync));
    }

    /// <summary>
    /// 发布审计 Outbox 消息到 RabbitMQ。
    /// </summary>
    /// <param name="message">待发布消息。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task PublishAsync(AuditOutboxMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ValidateConfiguration();
        DateTime startedAtUtc = _timeProvider.UtcNow;
        _runtimeComponentHealthRegistry?.ReportHeartbeat(ComponentName, RuntimeComponentType.ExternalDependency, startedAtUtc, message.EventType);
        RabbitMqPublishRequest publishRequest = BuildPublishRequest(message);
        int retryCount = _options.PublishRetryCount > 0 ? _options.PublishRetryCount : 1;
        int initialDelayMilliseconds = _options.InitialRetryDelayMilliseconds > 0 ? _options.InitialRetryDelayMilliseconds : 100;

        for (int attempt = 1; attempt <= retryCount; attempt++)
        {
            try
            {
                await _publishExecutor.PublishAsync(publishRequest, cancellationToken);
                _telemetry.RecordPublishSuccess();
                long progressValue = Interlocked.Increment(ref _publishedCount);
                double latencyMs = (_timeProvider.UtcNow - startedAtUtc).TotalMilliseconds;
                _runtimeComponentHealthRegistry?.ReportProgress(ComponentName, RuntimeComponentType.ExternalDependency, progressValue, _timeProvider.UtcNow, null, latencyMs, $"publish-attempt:{attempt}");
                _logger.LogInformation(
                    "RabbitMQ publish succeeded. OutboxId={OutboxId}, Attempt={Attempt}",
                    message.OutboxId,
                    attempt);
                return;
            }
            catch (Exception ex)
            {
                _runtimeComponentHealthRegistry?.ReportFailure(ComponentName, RuntimeComponentType.ExternalDependency, _timeProvider.UtcNow, ex.Message);
                if (attempt >= retryCount)
                {
                    _telemetry.RecordPublishFailure();
                    await TryPublishDeadLetterAsync(message, ex, cancellationToken);
                    throw;
                }

                int delayMilliseconds = initialDelayMilliseconds * (int)Math.Pow(2, attempt - 1);
                _telemetry.RecordPublishRetry();
                _logger.LogWarning(
                    ex,
                    "RabbitMQ publish failed and will retry. OutboxId={OutboxId}, Attempt={Attempt}, DelayMs={DelayMs}",
                    message.OutboxId,
                    attempt,
                    delayMilliseconds);
                await Task.Delay(delayMilliseconds, cancellationToken);
            }
        }
    }

    /// <summary>
    /// 尝试将失败消息投递到死信交换机。
    /// </summary>
    /// <param name="message">原始消息。</param>
    /// <param name="exception">发布异常。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task TryPublishDeadLetterAsync(AuditOutboxMessage message, Exception exception, CancellationToken cancellationToken)
    {
        if (!_options.EnableDeadLetter)
        {
            return;
        }

        DeadLetterAuditOutboxMessage deadLetterMessage = new(
            message.OutboxId,
            message.EventType,
            message.Payload,
            message.PublishedAtUtc,
            exception.Message,
            _timeProvider.UtcNow);
        byte[] deadLetterBody = JsonSerializer.SerializeToUtf8Bytes(deadLetterMessage);
        RabbitMqPublishRequest deadLetterRequest = new(
            _options.RabbitMqConnectionString,
            _options.RabbitMqDeadLetterExchange,
            _options.RabbitMqDeadLetterRoutingKey,
            _options.RabbitMqDeadLetterQueue,
            null,
            null,
            null,
            _options.RabbitMqConfirmTimeoutMilliseconds,
            deadLetterBody);

        try
        {
            await _publishExecutor.PublishAsync(deadLetterRequest, cancellationToken);
            _telemetry.RecordDeadLetterSuccess();
            _logger.LogError(
                exception,
                "RabbitMQ publish failed and dead-letter publish succeeded. OutboxId={OutboxId}",
                message.OutboxId);
        }
        catch (Exception deadLetterException)
        {
            _runtimeComponentHealthRegistry?.ReportFailure(ComponentName, RuntimeComponentType.ExternalDependency, _timeProvider.UtcNow, deadLetterException.Message);
            _telemetry.RecordDeadLetterFailure();
            _logger.LogError(
                deadLetterException,
                "RabbitMQ dead-letter publish failed. OutboxId={OutboxId}",
                message.OutboxId);
        }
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

        if (string.IsNullOrWhiteSpace(_options.RabbitMqQueue))
        {
            throw new InvalidOperationException("RabbitMQ queue is missing.");
        }

        if (_options.RabbitMqConfirmTimeoutMilliseconds <= 0)
        {
            throw new InvalidOperationException("RabbitMQ confirm timeout must be greater than zero.");
        }

        if (_options.EnableDeadLetter && string.IsNullOrWhiteSpace(_options.RabbitMqDeadLetterExchange))
        {
            throw new InvalidOperationException("RabbitMQ dead-letter exchange is missing.");
        }

        if (_options.EnableDeadLetter && string.IsNullOrWhiteSpace(_options.RabbitMqDeadLetterRoutingKey))
        {
            throw new InvalidOperationException("RabbitMQ dead-letter routing key is missing.");
        }

        if (_options.EnableDeadLetter && string.IsNullOrWhiteSpace(_options.RabbitMqDeadLetterQueue))
        {
            throw new InvalidOperationException("RabbitMQ dead-letter queue is missing.");
        }
    }

    /// <summary>
    /// 构建标准发布请求。
    /// </summary>
    /// <param name="message">待发布消息。</param>
    /// <returns>RabbitMQ 发布请求。</returns>
    private RabbitMqPublishRequest BuildPublishRequest(AuditOutboxMessage message)
    {
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(message);
        string? deadLetterExchange = _options.EnableDeadLetter ? _options.RabbitMqDeadLetterExchange : null;
        string? deadLetterRoutingKey = _options.EnableDeadLetter ? _options.RabbitMqDeadLetterRoutingKey : null;
        string? deadLetterQueue = _options.EnableDeadLetter ? _options.RabbitMqDeadLetterQueue : null;
        return new RabbitMqPublishRequest(
            _options.RabbitMqConnectionString,
            _options.RabbitMqExchange,
            _options.RabbitMqRoutingKey,
            _options.RabbitMqQueue,
            deadLetterExchange,
            deadLetterRoutingKey,
            deadLetterQueue,
            _options.RabbitMqConfirmTimeoutMilliseconds,
            body);
    }

    /// <summary>
    /// 鎵ц发布器恢复动作，主动探测 RabbitMQ 连接并重置本地进度计数。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>恢复结果描述。</returns>
    private async Task<string> RecoverPublisherAsync(CancellationToken cancellationToken)
    {
        ValidateConfiguration();
        await _publishExecutor.ProbeAsync(_options.RabbitMqConnectionString, cancellationToken);
        Interlocked.Exchange(ref _publishedCount, 0);
        return "rabbitmq audit publisher probe succeeded";
    }

    /// <summary>
    /// 验证发布器恢复后仍可访问 RabbitMQ。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否验证成功。</returns>
    private async Task<bool> VerifyPublisherAsync(CancellationToken cancellationToken)
    {
        ValidateConfiguration();
        await _publishExecutor.ProbeAsync(_options.RabbitMqConnectionString, cancellationToken);
        return true;
    }
}
