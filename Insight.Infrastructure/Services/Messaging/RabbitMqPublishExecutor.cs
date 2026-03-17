using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Infrastructure.Modules.AuditOutbox.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using RabbitMQ.Client;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.Messaging;

/// <summary>
/// RabbitMQ 发布执行器实现。
/// </summary>
public sealed class RabbitMqPublishExecutor : IRabbitMqPublishExecutor, IDisposable
{
    /// <summary>
    /// 组件名称。
    /// </summary>
    private const string ComponentName = "RabbitMqPublishExecutor";

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    private const string ModuleName = "Platform";

    /// <summary>
    /// 异步同步信号量。
    /// </summary>
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    /// <summary>
    /// 当前连接字符串。
    /// </summary>
    private string? _connectionString;

    /// <summary>
    /// RabbitMQ 长连接实例。
    /// </summary>
    private IConnection? _connection;

    /// <summary>
    /// RabbitMQ 发布通道实例。
    /// </summary>
    private IChannel? _channel;

    /// <summary>
    /// 是否已释放资源。
    /// </summary>
    private bool _disposed;

    /// <summary>
    /// 运行时组件健康注册表。
    /// </summary>
    private readonly IRuntimeComponentHealthRegistry? _runtimeComponentHealthRegistry;

    /// <summary>
    /// 组件恢复注册表。
    /// </summary>
    private readonly IComponentRecoveryRegistry? _componentRecoveryRegistry;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 已发布消息总数。
    /// </summary>
    private long _publishedCount;

    /// <summary>
    /// 初始化 RabbitMQ 发布执行器实例。
    /// </summary>
    /// <param name="runtimeComponentHealthRegistry">运行时组件健康注册表。</param>
    /// <param name="componentRecoveryRegistry">组件恢复注册表。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public RabbitMqPublishExecutor(IRuntimeComponentHealthRegistry? runtimeComponentHealthRegistry = null, IComponentRecoveryRegistry? componentRecoveryRegistry = null, ITimeProvider? timeProvider = null)
    {
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry;
        _componentRecoveryRegistry = componentRecoveryRegistry;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        _componentRecoveryRegistry?.Register(new ComponentRecoveryRegistration(
            ComponentName,
            ComponentRecoveryKind.RebuildConnection,
            ModuleName,
            RecoverConnectionAsync,
            VerifyConnectionAsync));
    }

    /// <summary>
    /// 执行 RabbitMQ 消息发布。
    /// </summary>
    /// <param name="request">发布请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task PublishAsync(RabbitMqPublishRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        DateTime startedAtUtc = _timeProvider.UtcNow;
        _runtimeComponentHealthRegistry?.ReportHeartbeat(ComponentName, RuntimeComponentType.ExternalDependency, startedAtUtc, "publish-started");
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            ThrowIfDisposed();
            await EnsureChannelAsync(request.ConnectionString, cancellationToken);
            await EnsureTopologyAsync(request, cancellationToken);
            await PublishCoreAsync(request, cancellationToken);
            long progressValue = Interlocked.Increment(ref _publishedCount);
            double latencyMs = (_timeProvider.UtcNow - startedAtUtc).TotalMilliseconds;
            _runtimeComponentHealthRegistry?.ReportProgress(ComponentName, RuntimeComponentType.ExternalDependency, progressValue, _timeProvider.UtcNow, null, latencyMs, "publish-succeeded");
        }
        catch (Exception ex)
        {
            _runtimeComponentHealthRegistry?.ReportFailure(ComponentName, RuntimeComponentType.ExternalDependency, _timeProvider.UtcNow, ex.Message);
            throw;
        }
        finally
        {
            _semaphore.Release();
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    /// <summary>
    /// 探测 RabbitMQ 连接可用性。
    /// </summary>
    /// <param name="connectionString">RabbitMQ 连接字符串。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task ProbeAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("RabbitMQ connection string is missing.");
        }

        DateTime startedAtUtc = _timeProvider.UtcNow;
        cancellationToken.ThrowIfCancellationRequested();
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            ThrowIfDisposed();
            await EnsureChannelAsync(connectionString, cancellationToken);
            double latencyMs = (_timeProvider.UtcNow - startedAtUtc).TotalMilliseconds;
            _runtimeComponentHealthRegistry?.ReportProgress(ComponentName, RuntimeComponentType.ExternalDependency, _publishedCount, _timeProvider.UtcNow, null, latencyMs, "probe-succeeded");
        }
        catch (Exception ex)
        {
            _runtimeComponentHealthRegistry?.ReportFailure(ComponentName, RuntimeComponentType.ExternalDependency, _timeProvider.UtcNow, ex.Message);
            throw;
        }
        finally
        {
            _semaphore.Release();
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    /// <summary>
    /// 释放 RabbitMQ 连接与通道资源。
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _semaphore.Wait();
        try
        {
            if (_disposed)
            {
                return;
            }

            _channel?.Dispose();
            _connection?.Dispose();
            _channel = null;
            _connection = null;
            _disposed = true;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// 确保可用连接与通道已创建。
    /// </summary>
    /// <param name="connectionString">连接字符串。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task EnsureChannelAsync(string connectionString, CancellationToken cancellationToken)
    {
        bool shouldRecreate = _connection == null
            || !_connection.IsOpen
            || _channel == null
            || !_channel.IsOpen
            || !string.Equals(_connectionString, connectionString, StringComparison.Ordinal);

        if (!shouldRecreate)
        {
            return;
        }

        _channel?.Dispose();
        _connection?.Dispose();
        ConnectionFactory factory = new()
        {
            Uri = new Uri(connectionString)
        };
        _connection = await factory.CreateConnectionAsync(cancellationToken: cancellationToken);
        _channel = await _connection.CreateChannelAsync(
            new CreateChannelOptions(true, true, null, null),
            cancellationToken);
        _connectionString = connectionString;
    }

    /// <summary>
    /// 确保交换机与队列拓扑已声明。
    /// </summary>
    /// <param name="request">发布请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task EnsureTopologyAsync(RabbitMqPublishRequest request, CancellationToken cancellationToken)
    {
        if (_channel == null)
        {
            throw new InvalidOperationException("RabbitMQ channel is not initialized.");
        }

        await _channel.ExchangeDeclareAsync(request.Exchange, ExchangeType.Direct, durable: true, autoDelete: false, cancellationToken: cancellationToken);

        Dictionary<string, object?>? queueArguments = null;
        if (!string.IsNullOrWhiteSpace(request.DeadLetterExchange))
        {
            await _channel.ExchangeDeclareAsync(request.DeadLetterExchange, ExchangeType.Direct, durable: true, autoDelete: false, cancellationToken: cancellationToken);
            queueArguments = new Dictionary<string, object?>
            {
                { "x-dead-letter-exchange", request.DeadLetterExchange! }
            };

            if (!string.IsNullOrWhiteSpace(request.DeadLetterRoutingKey))
            {
                queueArguments["x-dead-letter-routing-key"] = request.DeadLetterRoutingKey!;
            }
        }

        await _channel.QueueDeclareAsync(request.Queue, durable: true, exclusive: false, autoDelete: false, arguments: queueArguments, cancellationToken: cancellationToken);
        await _channel.QueueBindAsync(request.Queue, request.Exchange, request.RoutingKey, cancellationToken: cancellationToken);
        if (!string.IsNullOrWhiteSpace(request.DeadLetterExchange) && !string.IsNullOrWhiteSpace(request.DeadLetterRoutingKey))
        {
            string deadLetterQueue = !string.IsNullOrWhiteSpace(request.DeadLetterQueue) ? request.DeadLetterQueue : request.Queue + ".dead";
            await _channel.QueueDeclareAsync(deadLetterQueue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: cancellationToken);
            await _channel.QueueBindAsync(deadLetterQueue, request.DeadLetterExchange, request.DeadLetterRoutingKey, cancellationToken: cancellationToken);
        }
    }

    /// <summary>
    /// 通过确认模式发布消息。
    /// </summary>
    /// <param name="request">发布请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task PublishCoreAsync(RabbitMqPublishRequest request, CancellationToken cancellationToken)
    {
        if (_channel == null)
        {
            throw new InvalidOperationException("RabbitMQ channel is not initialized.");
        }

        BasicProperties properties = new();
        properties.Persistent = true;
        int timeoutMilliseconds = request.ConfirmTimeoutMilliseconds > 0 ? request.ConfirmTimeoutMilliseconds : 5000;
        using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromMilliseconds(timeoutMilliseconds));
        await _channel.BasicPublishAsync(request.Exchange, request.RoutingKey, mandatory: false, basicProperties: properties, body: request.Body, cancellationToken: timeoutCts.Token);
    }

    /// <summary>
    /// 在对象被释放时抛出异常。
    /// </summary>
    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(RabbitMqPublishExecutor));
        }
    }

    /// <summary>
    /// 执行连接恢复。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>恢复结果描述。</returns>
    private async Task<string> RecoverConnectionAsync(CancellationToken cancellationToken)
    {
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            _channel?.Dispose();
            _connection?.Dispose();
            _channel = null;
            _connection = null;
            return "rabbitmq connection reset";
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// 验证连接恢复结果。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否验证成功。</returns>
    private Task<bool> VerifyConnectionAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(_connection == null && _channel == null);
    }
}
