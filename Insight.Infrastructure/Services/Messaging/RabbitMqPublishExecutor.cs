using Insight.Infrastructure.Modules.AuditOutbox.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Models;
using RabbitMQ.Client;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.Messaging;

/// <summary>
/// RabbitMQ 发布执行器实现。
/// </summary>
public sealed class RabbitMqPublishExecutor : IRabbitMqPublishExecutor, IDisposable
{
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
    /// 执行 RabbitMQ 消息发布。
    /// </summary>
    /// <param name="request">发布请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task PublishAsync(RabbitMqPublishRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            ThrowIfDisposed();
            await EnsureChannelAsync(request.ConnectionString, cancellationToken);
            await EnsureTopologyAsync(request, cancellationToken);
            await PublishCoreAsync(request, cancellationToken);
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

        cancellationToken.ThrowIfCancellationRequested();
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            ThrowIfDisposed();
            await EnsureChannelAsync(connectionString, cancellationToken);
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
}


