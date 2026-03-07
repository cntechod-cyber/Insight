namespace Insight.Web.Services;

/// <summary>
/// 审计消息队列配置项。
/// </summary>
public sealed class AuditMessageQueueOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "AuditMessageQueue";

    /// <summary>
    /// 队列提供器类型，支持 Memory 或 RabbitMQ。
    /// </summary>
    public string Provider { get; set; } = "Memory";

    /// <summary>
    /// RabbitMQ 连接字符串。
    /// </summary>
    public string RabbitMqConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// RabbitMQ 交换机名称。
    /// </summary>
    public string RabbitMqExchange { get; set; } = "insight.audit";

    /// <summary>
    /// RabbitMQ 路由键。
    /// </summary>
    public string RabbitMqRoutingKey { get; set; } = "audit.outbox";
}
