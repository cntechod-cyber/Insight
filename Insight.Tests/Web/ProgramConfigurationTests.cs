using FluentAssertions;
using Insight.Web.Services.Options;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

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
                        ["OpenTelemetry:UseJaegerExporter"] = "false",
                        ["Startup:ApplyMigrationsOnStartup"] = "false",
                        ["Startup:FailOnPendingMigrations"] = "false"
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
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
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
            })
            .Build();
        OpenTelemetryOptions options = new();
        configuration.GetSection(OpenTelemetryOptions.SectionName).Bind(options);
        options.UseConsoleExporter.Should().BeTrue();
        options.UseOtlpExporter.Should().BeTrue();
        options.UseJaegerExporter.Should().BeTrue();
    }

    [Test]
    public async Task Should_DisableRateLimiter_When_Configured()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["GatewayRateLimiting:Enabled"] = "false",
                ["GatewayRateLimiting:PermitLimit"] = "1",
                ["GatewayRateLimiting:WindowSeconds"] = "60",
                ["GatewayRateLimiting:QueueLimit"] = "0"
            })
            .Build();
        GatewayRateLimitingOptions options = new();
        configuration.GetSection(GatewayRateLimitingOptions.SectionName).Bind(options);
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
                        ["OpenTelemetry:OtlpProtocol"] = "grpc",
                        ["Startup:ApplyMigrationsOnStartup"] = "false",
                        ["Startup:FailOnPendingMigrations"] = "false"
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
                        ["OpenTelemetry:JaegerPort"] = "6831",
                        ["Startup:ApplyMigrationsOnStartup"] = "false",
                        ["Startup:FailOnPendingMigrations"] = "false"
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
                        ["GatewayRateLimiting:QueueLimit"] = "0",
                        ["Startup:ApplyMigrationsOnStartup"] = "false",
                        ["Startup:FailOnPendingMigrations"] = "false"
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
