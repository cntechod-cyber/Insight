using FluentAssertions;
using Insight.Infrastructure.Modules.SystemManagement.Services.Messaging;
using NUnit.Framework;
using System.Diagnostics.Metrics;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class RabbitMqPublisherTelemetryTests
{
    [Test]
    public void Should_RecordAllCounters_When_MethodsCalled()
    {
        Dictionary<string, long> measurements = [];
        using MeterListener listener = new();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Meter.Name == "Insight.RabbitMqPublisher")
            {
                meterListener.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((instrument, measurement, _, _) =>
        {
            long current = measurements.GetValueOrDefault(instrument.Name, 0);
            measurements[instrument.Name] = current + measurement;
        });
        listener.Start();
        RabbitMqPublisherTelemetry telemetry = new();

        telemetry.RecordPublishSuccess();
        telemetry.RecordPublishRetry();
        telemetry.RecordPublishFailure();
        telemetry.RecordDeadLetterSuccess();
        telemetry.RecordDeadLetterFailure();

        measurements["insight.rabbitmq.publish.success"].Should().Be(1);
        measurements["insight.rabbitmq.publish.retry"].Should().Be(1);
        measurements["insight.rabbitmq.publish.failure"].Should().Be(1);
        measurements["insight.rabbitmq.deadletter.success"].Should().Be(1);
        measurements["insight.rabbitmq.deadletter.failure"].Should().Be(1);
    }
}


