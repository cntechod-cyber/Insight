using FluentAssertions;
using Insight.Infrastructure.Core.DependencyInjection;
using Insight.Infrastructure.Modules.UserProfileManagement.Services;
using Insight.Shared.Cache.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class InfrastructureServiceCollectionExtensionsTests
{
    [Test]
    public void Should_ThrowException_When_ConnectionStringMissing()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        Action action = () => services.AddInfrastructureServices(configuration);

        action.Should().Throw<InvalidOperationException>();
    }

    [Test]
    public void Should_RegisterCoreServices_When_ConnectionStringProvided()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var hostEnvironment = new Mock<IHostEnvironment>();
        hostEnvironment.SetupGet(x => x.ContentRootPath).Returns("C:\\temp");
        services.AddSingleton(hostEnvironment.Object);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "DataSource=:memory:",
                ["Caching:Provider"] = "Memory",
                ["FeatureFlags:Defaults:FlagA"] = "true"
            })
            .Build();

        services.AddInfrastructureServices(configuration);
        var provider = services.BuildServiceProvider();

        provider.GetService<IAdminKeyService>().Should().NotBeNull();
        provider.GetService<IFeatureFlagService>().Should().NotBeNull();
        provider.GetService<ICacheService>().Should().NotBeNull();
        provider.GetService<IAuditOutboxMessagePublisher>().Should().NotBeNull();
        provider.GetService<UserProfileSeedInitializer>().Should().NotBeNull();
    }
}


