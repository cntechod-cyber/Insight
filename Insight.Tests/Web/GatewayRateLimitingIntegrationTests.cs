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
    public async Task Should_UseIpPartition_When_DifferentIpsCallSameEndpoint()
    {
        await using var factory = CreateFactory();
        using var clientA = factory.CreateClient();
        using var clientB = factory.CreateClient();
        clientA.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.11");
        clientB.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.12");

        Task<System.Net.HttpStatusCode>[] callsA = Enumerable.Range(0, 60)
            .Select(async _ => (await clientA.GetAsync("/api/v1/system/status")).StatusCode)
            .ToArray();
        System.Net.HttpStatusCode[] statusesA = await Task.WhenAll(callsA);

        Task<System.Net.HttpStatusCode>[] callsB = Enumerable.Range(0, 10)
            .Select(async _ => (await clientB.GetAsync("/api/v1/system/status")).StatusCode)
            .ToArray();
        System.Net.HttpStatusCode[] statusesB = await Task.WhenAll(callsB);

        statusesA.Should().Contain(System.Net.HttpStatusCode.TooManyRequests);
        statusesB.Should().NotContain(System.Net.HttpStatusCode.TooManyRequests);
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
