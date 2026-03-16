namespace Insight.Infrastructure.Modules.AuditOutbox.Interfaces;

/// <summary>
/// RabbitMQ 发布者遥测接口，用于记录发布相关指标
/// </summary>
public interface IRabbitMqPublisherTelemetry
{
    /// <summary>
    /// 记录一次成功发布
    /// </summary>
    void RecordPublishSuccess();

    /// <summary>
    /// 记录一次发布重试
    /// </summary>
    void RecordPublishRetry();

    /// <summary>
    /// 记录一次发布失败
    /// </summary>
    void RecordPublishFailure();

    /// <summary>
    /// 记录一次死信队列投递成功
    /// </summary>
    void RecordDeadLetterSuccess();

    /// <summary>
    /// 记录一次死信队列投递失败
    /// </summary>
    void RecordDeadLetterFailure();
}


