using Insight.Infrastructure.Interfaces;
using Insight.Infrastructure.Models;
using RabbitMQ.Client;

namespace Insight.Infrastructure.Services.Messaging;

/// <summary>
/// RabbitMQ 发布执行器实现。
/// </summary>
public sealed class RabbitMqPublishExecutor : IRabbitMqPublishExecutor, IDisposable
{
    /// <summary>
    /// 同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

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
    private IModel? _channel;

    /// <summary>
    /// 发布通道是否已开启确认模式。
    /// </summary>
    private bool _confirmModeEnabled;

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
    public Task PublishAsync(RabbitMqPublishRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_syncRoot)
        {
            ThrowIfDisposed();
            EnsureChannel(request.ConnectionString);
            EnsureTopology(request);
            PublishCore(request);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    /// <summary>
    /// 探测 RabbitMQ 连接可用性。
    /// </summary>
    /// <param name="connectionString">RabbitMQ 连接字符串。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public Task ProbeAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("RabbitMQ connection string is missing.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        lock (_syncRoot)
        {
            ThrowIfDisposed();
            EnsureChannel(connectionString);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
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

        lock (_syncRoot)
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
    }

    /// <summary>
    /// 确保可用连接与通道已创建。
    /// </summary>
    /// <param name="connectionString">连接字符串。</param>
    private void EnsureChannel(string connectionString)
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
            Uri = new Uri(connectionString),
            DispatchConsumersAsync = true
        };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _confirmModeEnabled = false;
        _connectionString = connectionString;
    }

    /// <summary>
    /// 确保交换机与队列拓扑已声明。
    /// </summary>
    /// <param name="request">发布请求。</param>
    private void EnsureTopology(RabbitMqPublishRequest request)
    {
        if (_channel == null)
        {
            throw new InvalidOperationException("RabbitMQ channel is not initialized.");
        }

        _channel.ExchangeDeclare(request.Exchange, ExchangeType.Direct, durable: true, autoDelete: false);

        Dictionary<string, object>? queueArguments = null;
        if (!string.IsNullOrWhiteSpace(request.DeadLetterExchange))
        {
            _channel.ExchangeDeclare(request.DeadLetterExchange, ExchangeType.Direct, durable: true, autoDelete: false);
            queueArguments = new Dictionary<string, object>
            {
                { "x-dead-letter-exchange", request.DeadLetterExchange! }
            };

            if (!string.IsNullOrWhiteSpace(request.DeadLetterRoutingKey))
            {
                queueArguments["x-dead-letter-routing-key"] = request.DeadLetterRoutingKey!;
            }
        }

        _channel.QueueDeclare(request.Queue, durable: true, exclusive: false, autoDelete: false, arguments: queueArguments);
        _channel.QueueBind(request.Queue, request.Exchange, request.RoutingKey);
        if (!string.IsNullOrWhiteSpace(request.DeadLetterExchange) && !string.IsNullOrWhiteSpace(request.DeadLetterRoutingKey))
        {
            string deadLetterQueue = !string.IsNullOrWhiteSpace(request.DeadLetterQueue) ? request.DeadLetterQueue : request.Queue + ".dead";
            _channel.QueueDeclare(deadLetterQueue, durable: true, exclusive: false, autoDelete: false, arguments: null);
            _channel.QueueBind(deadLetterQueue, request.DeadLetterExchange, request.DeadLetterRoutingKey);
        }
    }

    /// <summary>
    /// 通过确认模式发布消息。
    /// </summary>
    /// <param name="request">发布请求。</param>
    private void PublishCore(RabbitMqPublishRequest request)
    {
        if (_channel == null)
        {
            throw new InvalidOperationException("RabbitMQ channel is not initialized.");
        }

        if (!_confirmModeEnabled)
        {
            _channel.ConfirmSelect();
            _confirmModeEnabled = true;
        }

        IBasicProperties properties = _channel.CreateBasicProperties();
        properties.Persistent = true;
        _channel.BasicPublish(request.Exchange, request.RoutingKey, mandatory: false, basicProperties: properties, body: request.Body);
        int timeoutMilliseconds = request.ConfirmTimeoutMilliseconds > 0 ? request.ConfirmTimeoutMilliseconds : 5000;
        _channel.WaitForConfirmsOrDie(TimeSpan.FromMilliseconds(timeoutMilliseconds));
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
