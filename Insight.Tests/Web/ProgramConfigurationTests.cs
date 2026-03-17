using FluentAssertions;
using Insight.Web.Core.Observability;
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
        string databasePath = CreateTestDatabasePath();
        try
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
                            ["ConnectionStrings:DefaultConnection"] = $"Data Source={databasePath}",
                            ["Startup:ApplyMigrationsOnStartup"] = "true",
                            ["Startup:FailOnPendingMigrations"] = "false",
                            ["Startup:SkipDataSeedOnStartup"] = "true"
                        });
                    });
                });

            _ = factory.CreateClient();

            var tracerProvider = factory.Services.GetService<TracerProvider>();
            tracerProvider.Should().NotBeNull();

            var meterProvider = factory.Services.GetService<MeterProvider>();
            meterProvider.Should().NotBeNull();
        }
        finally
        {
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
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
                ["OpenTelemetry:OtlpProtocol"] = "http/protobuf"
            })
            .Build();
        OpenTelemetryOptions options = new();
        configuration.GetSection(OpenTelemetryOptions.SectionName).Bind(options);
        options.UseConsoleExporter.Should().BeTrue();
        options.UseOtlpExporter.Should().BeTrue();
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
    public void Should_FailStartup_When_ReadinessValidationFails()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["Authentication:ApiKey"] = string.Empty,
                        ["Startup:ApplyMigrationsOnStartup"] = "false",
                        ["Startup:FailOnPendingMigrations"] = "false",
                        ["Startup:SkipDataSeedOnStartup"] = "true"
                    });
                });
            });

        Action action = () => _ = factory.CreateClient();

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*startup readiness validation failed*authentication api key is missing*");
    }



    [Test]
    public void Should_ConfigureOtlpExporter_When_Enabled()
    {
        string databasePath = CreateTestDatabasePath();
        try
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
                            ["ConnectionStrings:DefaultConnection"] = $"Data Source={databasePath}",
                            ["Startup:ApplyMigrationsOnStartup"] = "true",
                            ["Startup:FailOnPendingMigrations"] = "false",
                            ["Startup:SkipDataSeedOnStartup"] = "true"
                        });
                    });
                });

            _ = factory.CreateClient();

            var tracerProvider = factory.Services.GetService<TracerProvider>();
            tracerProvider.Should().NotBeNull();
        }
        finally
        {
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    [Test]
    public async Task Should_DisableRateLimiting_When_Configured()
    {
        string databasePath = CreateTestDatabasePath();
        try
        {
            using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureAppConfiguration((_, config) =>
                    {
                        config.AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["GatewayRateLimiting:Enabled"] = "false",
                            ["GatewayRateLimiting:PermitLimit"] = "1",
                            ["GatewayRateLimiting:WindowSeconds"] = "60",
                            ["GatewayRateLimiting:QueueLimit"] = "0",
                            ["ConnectionStrings:DefaultConnection"] = $"Data Source={databasePath}",
                            ["Startup:ApplyMigrationsOnStartup"] = "true",
                            ["Startup:FailOnPendingMigrations"] = "false",
                            ["Startup:SkipDataSeedOnStartup"] = "true"
                        });
                    });
                });

            var client = factory.CreateClient();

            var responses = new List<HttpResponseMessage>();
            for (int i = 0; i < 5; i++)
            {
                responses.Add(await client.GetAsync("/api/v1/system/status"));
            }

            responses.Should().OnlyContain(r => r.StatusCode != System.Net.HttpStatusCode.TooManyRequests);
        }
        finally
        {
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    private static string CreateTestDatabasePath()
    {
        return Path.Combine(Path.GetTempPath(), $"insight-tests-{Guid.NewGuid():N}.db");
    }
}


