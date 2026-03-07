using FluentAssertions;
using Insight.Web.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class RabbitMqAuditOutboxMessagePublisherTests
{
    [Test]
    public async Task Should_ThrowException_When_ConnectionStringMissing()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = string.Empty,
            RabbitMqExchange = "insight.audit",
            RabbitMqRoutingKey = "audit.outbox"
        };
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(Options.Create(options), logger.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(1, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task Should_PublishWithoutException_When_ConfigurationValid()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = "amqp://guest:guest@localhost:5672/",
            RabbitMqExchange = "insight.audit",
            RabbitMqRoutingKey = "audit.outbox"
        };
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(Options.Create(options), logger.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(2, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        await action.Should().NotThrowAsync();
    }
}
