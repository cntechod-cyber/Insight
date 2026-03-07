namespace Insight.Web.Services;

/// <summary>
/// RabbitMQ 发布请求模型。
/// </summary>
/// <param name="ConnectionString">RabbitMQ 连接字符串。</param>
/// <param name="Exchange">交换机名称。</param>
/// <param name="RoutingKey">路由键。</param>
/// <param name="Queue">队列名称。</param>
/// <param name="DeadLetterExchange">死信交换机名称。</param>
/// <param name="DeadLetterRoutingKey">死信路由键。</param>
/// <param name="DeadLetterQueue">死信队列名称。</param>
/// <param name="ConfirmTimeoutMilliseconds">发布确认超时时间（毫秒）。</param>
/// <param name="Body">消息体字节数组。</param>
public sealed record RabbitMqPublishRequest(
    string ConnectionString,
    string Exchange,
    string RoutingKey,
    string Queue,
    string? DeadLetterExchange,
    string? DeadLetterRoutingKey,
    string? DeadLetterQueue,
    int ConfirmTimeoutMilliseconds,
    byte[] Body);
