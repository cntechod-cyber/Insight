using Insight.Infrastructure.Modules.AuditOutbox.Interfaces;
using System.Diagnostics.Metrics;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.Messaging;
/// <summary>
/// RabbitMQ 发布者遥测实现，用于记录发布相关指标。
/// </summary>
public sealed class RabbitMqPublisherTelemetry : IRabbitMqPublisherTelemetry
{
    /// <summary>
    /// 用于创建和管理指标的 Meter 实例。
    /// </summary>
    private static readonly Meter Meter = new("Insight.RabbitMqPublisher", "1.0.0");

    /// <summary>
    /// 记录消息发布成功次数的计数器。
    /// </summary>
    private static readonly Counter<long> PublishSuccessCounter = Meter.CreateCounter<long>("insight.rabbitmq.publish.success");

    /// <summary>
    /// 记录消息发布重试次数的计数器。
    /// </summary>
    private static readonly Counter<long> PublishRetryCounter = Meter.CreateCounter<long>("insight.rabbitmq.publish.retry");

    /// <summary>
    /// 记录消息发布失败次数的计数器。
    /// </summary>
    private static readonly Counter<long> PublishFailureCounter = Meter.CreateCounter<long>("insight.rabbitmq.publish.failure");

    /// <summary>
    /// 记录消息成功转入死信队列次数的计数器。
    /// </summary>
    private static readonly Counter<long> DeadLetterSuccessCounter = Meter.CreateCounter<long>("insight.rabbitmq.deadletter.success");

    /// <summary>
    /// 记录消息转入死信队列失败次数的计数器。
    /// </summary>
    private static readonly Counter<long> DeadLetterFailureCounter = Meter.CreateCounter<long>("insight.rabbitmq.deadletter.failure");

    /// <summary>
    /// 记录一次消息发布成功事件。
    /// </summary>
    public void RecordPublishSuccess()
    {
        PublishSuccessCounter.Add(1);
    }

    /// <summary>
    /// 记录一次消息发布重试事件。
    /// </summary>
    public void RecordPublishRetry()
    {
        PublishRetryCounter.Add(1);
    }

    /// <summary>
    /// 记录一次消息发布失败事件。
    /// </summary>
    public void RecordPublishFailure()
    {
        PublishFailureCounter.Add(1);
    }

    /// <summary>
    /// 记录一次消息成功转入死信队列事件。
    /// </summary>
    public void RecordDeadLetterSuccess()
    {
        DeadLetterSuccessCounter.Add(1);
    }

    /// <summary>
    /// 记录一次消息转入死信队列失败事件。
    /// </summary>
    public void RecordDeadLetterFailure()
    {
        DeadLetterFailureCounter.Add(1);
    }
}


