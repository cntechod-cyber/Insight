using System.Diagnostics.Metrics;

namespace Insight.Web.Services;

public sealed class RabbitMqPublisherTelemetry : IRabbitMqPublisherTelemetry
{
    private static readonly Meter Meter = new("Insight.RabbitMqPublisher", "1.0.0");
    private static readonly Counter<long> PublishSuccessCounter = Meter.CreateCounter<long>("insight.rabbitmq.publish.success");
    private static readonly Counter<long> PublishRetryCounter = Meter.CreateCounter<long>("insight.rabbitmq.publish.retry");
    private static readonly Counter<long> PublishFailureCounter = Meter.CreateCounter<long>("insight.rabbitmq.publish.failure");
    private static readonly Counter<long> DeadLetterSuccessCounter = Meter.CreateCounter<long>("insight.rabbitmq.deadletter.success");
    private static readonly Counter<long> DeadLetterFailureCounter = Meter.CreateCounter<long>("insight.rabbitmq.deadletter.failure");

    public void RecordPublishSuccess()
    {
        PublishSuccessCounter.Add(1);
    }

    public void RecordPublishRetry()
    {
        PublishRetryCounter.Add(1);
    }

    public void RecordPublishFailure()
    {
        PublishFailureCounter.Add(1);
    }

    public void RecordDeadLetterSuccess()
    {
        DeadLetterSuccessCounter.Add(1);
    }

    public void RecordDeadLetterFailure()
    {
        DeadLetterFailureCounter.Add(1);
    }
}
