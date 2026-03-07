using RabbitMQ.Client;

namespace Insight.Web.Services;

/// <summary>
/// RabbitMQ 发布执行器实现。
/// </summary>
public sealed class RabbitMqPublishExecutor : IRabbitMqPublishExecutor
{
    /// <summary>
    /// 发布消息到 RabbitMQ 指定交换机与路由键。
    /// </summary>
    /// <param name="connectionString">RabbitMQ 连接字符串。</param>
    /// <param name="exchange">交换机名称。</param>
    /// <param name="routingKey">路由键。</param>
    /// <param name="body">消息体字节数组。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public Task PublishAsync(
        string connectionString,
        string exchange,
        string routingKey,
        byte[] body,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ConnectionFactory factory = new()
        {
            Uri = new Uri(connectionString)
        };
        using IConnection connection = factory.CreateConnection();
        using IModel channel = connection.CreateModel();
        channel.ExchangeDeclare(exchange, ExchangeType.Direct, durable: true, autoDelete: false);
        IBasicProperties properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        channel.BasicPublish(exchange, routingKey, mandatory: false, basicProperties: properties, body: body);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
