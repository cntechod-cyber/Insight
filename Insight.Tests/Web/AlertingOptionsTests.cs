using FluentAssertions;
using Insight.Web.Core.Observability;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class AlertingOptionsTests
{
    [Test]
    public void Should_ExposeExpectedDefaults_When_Created()
    {
        AlertingOptions options = new();

        AlertingOptions.SectionName.Should().Be("Alerting");
        options.Enabled.Should().BeFalse();
        options.OnCall.Should().Be("platform-oncall");
        options.EvaluationIntervalSeconds.Should().Be(30);
        options.SuppressionWindowSeconds.Should().Be(300);
        options.Rules.HealthReady5xxRateThreshold.Should().Be(0.05d);
        options.Rules.RabbitMqPublishFailureRateThreshold.Should().Be(0.01d);
        options.Rules.ApiP95LatencyMsThreshold.Should().Be(300);
        options.Rules.ApiP99LatencyMsThreshold.Should().Be(800);
        options.Rules.SampleWindowSize.Should().Be(20);
        options.Rules.MinSampleCount.Should().Be(5);
        options.Rules.RabbitMqLookbackMinutes.Should().Be(10);
    }
}


