namespace Insight.Infrastructure.Modules.AuditOutbox.Options;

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

    /// <summary>
    /// RabbitMQ 队列名称。
    /// </summary>
    public string RabbitMqQueue { get; set; } = "insight.audit.queue";

    /// <summary>
    /// RabbitMQ 发布确认超时时间（毫秒）。
    /// </summary>
    public int RabbitMqConfirmTimeoutMilliseconds { get; set; } = 5000;

    /// <summary>
    /// 发布失败重试次数。
    /// </summary>
    public int PublishRetryCount { get; set; } = 3;

    /// <summary>
    /// 初始重试间隔毫秒数。
    /// </summary>
    public int InitialRetryDelayMilliseconds { get; set; } = 200;

    /// <summary>
    /// 是否启用死信投递。
    /// </summary>
    public bool EnableDeadLetter { get; set; } = true;

    /// <summary>
    /// RabbitMQ 死信交换机名称。
    /// </summary>
    public string RabbitMqDeadLetterExchange { get; set; } = "insight.audit.dlx";

    /// <summary>
    /// RabbitMQ 死信路由键。
    /// </summary>
    public string RabbitMqDeadLetterRoutingKey { get; set; } = "audit.outbox.dead";

    /// <summary>
    /// RabbitMQ 死信队列名称。
    /// </summary>
    public string RabbitMqDeadLetterQueue { get; set; } = "insight.audit.dead.queue";
}


