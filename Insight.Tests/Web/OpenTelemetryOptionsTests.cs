using FluentAssertions;
using Insight.Web.Core.Observability;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class OpenTelemetryOptionsTests
{
    [Test]
    public void Should_ExposeExpectedDefaults_When_Created()
    {
        OpenTelemetryOptions options = new();

        OpenTelemetryOptions.SectionName.Should().Be("OpenTelemetry");
        options.Enabled.Should().BeTrue();
        options.ServiceName.Should().Be("Insight.Web");
        options.ServiceVersion.Should().Be("1.0.0");
        options.EnableTracing.Should().BeTrue();
        options.EnableMetrics.Should().BeTrue();
        options.UseConsoleExporter.Should().BeFalse();
        options.UseOtlpExporter.Should().BeFalse();
        options.OtlpEndpoint.Should().Be("http://localhost:4317");
        options.OtlpProtocol.Should().Be("grpc");
        options.TraceSamplingRatio.Should().Be(1.0d);
    }
}


