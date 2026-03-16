using FluentAssertions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class HealthEndpointIntegrationTests
{
    [Test]
    public async Task Should_ReturnSuccess_When_LiveAndReadyEndpointsCalled()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var liveResponse = await client.GetAsync("/health/live");
        var readyResponse = await client.GetAsync("/health/ready");
        var defaultResponse = await client.GetAsync("/health");

        liveResponse.IsSuccessStatusCode.Should().BeTrue();
        readyResponse.IsSuccessStatusCode.Should().BeTrue();
        defaultResponse.IsSuccessStatusCode.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnServiceUnavailable_When_ReadinessDependencyMissing()
    {
        await using var factory = CreateFactory()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, configurationBuilder) =>
                {
                    Dictionary<string, string?> values = new()
                    {
                        ["Authentication:ApiKey"] = string.Empty,
                        ["Startup:ApplyMigrationsOnStartup"] = "false",
                        ["Startup:FailOnPendingMigrations"] = "false",
                        ["Startup:SkipDataSeedOnStartup"] = "true"
                    };
                    configurationBuilder.AddInMemoryCollection(values);
                });
            });
        using var client = factory.CreateClient();

        var readyResponse = await client.GetAsync("/health/ready");

        readyResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.ServiceUnavailable);
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, configurationBuilder) =>
                {
                    Dictionary<string, string?> values = new()
                    {
                        ["Authentication:ApiKey"] = "integration-test-api-key",
                        ["Startup:ApplyMigrationsOnStartup"] = "false",
                        ["Startup:FailOnPendingMigrations"] = "false",
                        ["Startup:SkipDataSeedOnStartup"] = "true"
                    };
                    configurationBuilder.AddInMemoryCollection(values);
                });
                builder.ConfigureServices(services =>
                {
                    services.AddDataProtection().UseEphemeralDataProtectionProvider();
                });
            });
    }
}
