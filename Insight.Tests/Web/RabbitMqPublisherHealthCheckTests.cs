using FluentAssertions;
using Insight.Infrastructure.Interfaces;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services.Messaging;
using Insight.Web.Services.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class RabbitMqPublisherHealthCheckTests
{
    [Test]
    public async Task Should_ReturnHealthy_When_ProviderIsMemory()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "Memory"
        };
        IServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
        RabbitMqPublisherHealthCheck check = new(Options.Create(options), serviceProvider);

        HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Healthy);
    }

    [Test]
    public async Task Should_ReturnUnhealthy_When_RabbitMqConfigurationInvalid()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = string.Empty
        };
        IServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
        RabbitMqPublisherHealthCheck check = new(Options.Create(options), serviceProvider);

        HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
    }

    [Test]
    public async Task Should_ReturnHealthy_When_RabbitMqConfigurationValid_AndExecutorRegistered()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = "amqp://guest:guest@localhost:5672/",
            RabbitMqExchange = "insight.audit",
            RabbitMqRoutingKey = "audit.outbox",
            RabbitMqQueue = "insight.audit.queue"
        };
        ServiceCollection services = new();
        services.AddSingleton<IRabbitMqPublishExecutor, RabbitMqPublishExecutor>();
        IServiceProvider serviceProvider = services.BuildServiceProvider();
        RabbitMqPublisherHealthCheck check = new(Options.Create(options), serviceProvider);

        HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Healthy);
    }
}
