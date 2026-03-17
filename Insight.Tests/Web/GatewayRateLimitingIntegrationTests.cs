using FluentAssertions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class GatewayRateLimitingIntegrationTests
{
    [Test]
    public async Task Should_ReturnTooManyRequests_When_SameIpExceedsLimit()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.2");

        Task<System.Net.HttpStatusCode>[] calls = Enumerable.Range(0, 80)
            .Select(async _ => (await client.GetAsync("/api/v1/system/status")).StatusCode)
            .ToArray();
        System.Net.HttpStatusCode[] statuses = await Task.WhenAll(calls);

        statuses.Should().Contain(System.Net.HttpStatusCode.TooManyRequests);
    }

    [Test]
    public async Task Should_NotBypassRateLimit_When_ClientSpoofsDifferentForwardedHeaders()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        List<System.Net.HttpStatusCode> statuses = [];

        foreach (int i in Enumerable.Range(0, 70))
        {
            string spoofedIp = $"203.0.113.{(i % 50) + 1}";
            client.DefaultRequestHeaders.Remove("X-Forwarded-For");
            client.DefaultRequestHeaders.Add("X-Forwarded-For", spoofedIp);
            statuses.Add((await client.GetAsync("/api/v1/system/status")).StatusCode);
        }

        statuses.Should().Contain(System.Net.HttpStatusCode.TooManyRequests);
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
                        ["Authentication:ApiKey"] = "integration-rate-limit-api-key",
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
