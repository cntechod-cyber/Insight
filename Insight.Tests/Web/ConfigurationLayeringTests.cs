using FluentAssertions;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class ConfigurationLayeringTests
{
    [Test]
    public void Should_LoadDefaultValues_When_OnlyBaseSettingsLoaded()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(GetWebProjectPath())
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        configuration["AuditOutbox:BatchSize"].Should().Be("100");
    }

    [Test]
    public void Should_OverrideValues_When_EnvironmentSettingsLoaded()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(GetWebProjectPath())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: false)
            .Build();

        configuration["AuditOutbox:BatchSize"].Should().Be("50");
    }

    [Test]
    public void Should_UseExternalSecret_When_EnvironmentVariableOverridesApiKey()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(GetWebProjectPath())
            .AddJsonFile("appsettings.json", optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:ApiKey"] = "external-api-key"
            })
            .Build();

        configuration["Authentication:ApiKey"].Should().Be("external-api-key");
    }

    private static string GetWebProjectPath()
    {
        return Path.GetFullPath(Path.Combine(
            TestContext.CurrentContext.TestDirectory,
            "..",
            "..",
            "..",
            "..",
            "Insight.Web"));
    }
}

