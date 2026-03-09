using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using OpenTelemetry.Trace;
using OpenTelemetry.Metrics;
using Insight.Web.Services.Options;

namespace Insight.Tests.Web;

[TestFixture]
public class ProgramConfigurationTests
{
    [Test]
    public void Should_RegisterOpenTelemetryServices_When_Enabled()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["OpenTelemetry:Enabled"] = "true",
                        ["OpenTelemetry:EnableTracing"] = "true",
                        ["OpenTelemetry:EnableMetrics"] = "true",
                        ["OpenTelemetry:UseConsoleExporter"] = "true",
                        ["OpenTelemetry:UseOtlpExporter"] = "false",
                        ["OpenTelemetry:UseJaegerExporter"] = "false"
                    });
                });
            });

        // Trigger host initialization
        _ = factory.CreateClient();

        var tracerProvider = factory.Services.GetService<TracerProvider>();
        tracerProvider.Should().NotBeNull();

        var meterProvider = factory.Services.GetService<MeterProvider>();
        meterProvider.Should().NotBeNull();
    }

    [Test]
    public void Should_RegisterOpenTelemetryExporters_When_Configured()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    config.Sources.Clear();
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] = "DataSource=:memory:",
                        ["Authentication:ApiKey"] = "otel-api-key",
                        ["FileIntegrityBaseline:Enabled"] = "false",
                        ["OpenTelemetry:Enabled"] = "true",
                        ["OpenTelemetry:EnableTracing"] = "true",
                        ["OpenTelemetry:EnableMetrics"] = "true",
                        ["OpenTelemetry:UseConsoleExporter"] = "true",
                        ["OpenTelemetry:UseOtlpExporter"] = "true",
                        ["OpenTelemetry:OtlpEndpoint"] = "http://localhost:4317",
                        ["OpenTelemetry:OtlpProtocol"] = "http/protobuf",
                        ["OpenTelemetry:UseJaegerExporter"] = "true",
                        ["OpenTelemetry:JaegerHost"] = "localhost",
                        ["OpenTelemetry:JaegerPort"] = "6831"
                    });
                });
            });

        _ = factory.CreateClient();

        var tracerProvider = factory.Services.GetService<TracerProvider>();
        tracerProvider.Should().NotBeNull();
        var meterProvider = factory.Services.GetService<MeterProvider>();
        meterProvider.Should().NotBeNull();
        var options = factory.Services.GetRequiredService<IOptions<OpenTelemetryOptions>>().Value;
        options.UseConsoleExporter.Should().BeTrue();
        options.UseOtlpExporter.Should().BeTrue();
        options.UseJaegerExporter.Should().BeTrue();
    }

    [Test]
    public async Task Should_DisableRateLimiter_When_Configured()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    config.Sources.Clear();
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["GatewayRateLimiting:Enabled"] = "false",
                        ["ConnectionStrings:DefaultConnection"] = "DataSource=:memory:",
                        ["Authentication:ApiKey"] = "rate-limit-disabled-key",
                        ["FileIntegrityBaseline:Enabled"] = "false"
                    });
                });
            });

        using var client = factory.CreateClient();
        var response = await client.GetAsync("/health/live");

        response.IsSuccessStatusCode.Should().BeTrue();
        var options = factory.Services.GetRequiredService<IOptions<GatewayRateLimitingOptions>>().Value;
        options.Enabled.Should().BeFalse();
    }



    [Test]
    public void Should_ConfigureOtlpExporter_When_Enabled()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["OpenTelemetry:Enabled"] = "true",
                        ["OpenTelemetry:EnableTracing"] = "true",
                        ["OpenTelemetry:EnableMetrics"] = "true",
                        ["OpenTelemetry:UseOtlpExporter"] = "true",
                        ["OpenTelemetry:OtlpEndpoint"] = "http://localhost:4317",
                        ["OpenTelemetry:OtlpProtocol"] = "grpc"
                    });
                });
            });

        // Trigger host initialization
        _ = factory.CreateClient();

        // If no exception is thrown, it means configuration was successful
        var tracerProvider = factory.Services.GetService<TracerProvider>();
        tracerProvider.Should().NotBeNull();
    }

    [Test]
    public void Should_ConfigureJaegerExporter_When_Enabled()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["OpenTelemetry:Enabled"] = "true",
                        ["OpenTelemetry:EnableTracing"] = "true",
                        ["OpenTelemetry:UseJaegerExporter"] = "true",
                        ["OpenTelemetry:JaegerHost"] = "localhost",
                        ["OpenTelemetry:JaegerPort"] = "6831"
                    });
                });
            });

        // Trigger host initialization
        _ = factory.CreateClient();

        var tracerProvider = factory.Services.GetService<TracerProvider>();
        tracerProvider.Should().NotBeNull();
    }

    [Test]
    public async Task Should_DisableRateLimiting_When_Configured()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["GatewayRateLimiting:Enabled"] = "false",
                        // Set limits low so that if it WAS enabled, it would fail
                        ["GatewayRateLimiting:PermitLimit"] = "1",
                        ["GatewayRateLimiting:WindowSeconds"] = "60",
                        ["GatewayRateLimiting:QueueLimit"] = "0"
                    });
                });
            });

        var client = factory.CreateClient();

        // Send multiple requests. If rate limiting was enabled, the 2nd request would fail (PermitLimit=1).
        // Since it's disabled, all should succeed.
        
        var responses = new List<HttpResponseMessage>();
        for (int i = 0; i < 5; i++)
        {
            responses.Add(await client.GetAsync("/api/v1/system/status"));
        }

        responses.Should().OnlyContain(r => r.IsSuccessStatusCode);
    }
}
