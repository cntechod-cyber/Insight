namespace Insight.Web.Services;

public interface IRabbitMqPublisherTelemetry
{
    void RecordPublishSuccess();

    void RecordPublishRetry();

    void RecordPublishFailure();

    void RecordDeadLetterSuccess();

    void RecordDeadLetterFailure();
}
