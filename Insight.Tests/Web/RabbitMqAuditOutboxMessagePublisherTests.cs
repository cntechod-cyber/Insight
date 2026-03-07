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
            RabbitMqRoutingKey = "audit.outbox",
            EnableDeadLetter = false
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object);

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
            RabbitMqRoutingKey = "audit.outbox",
            PublishRetryCount = 3,
            InitialRetryDelayMilliseconds = 1,
            EnableDeadLetter = true,
            RabbitMqDeadLetterExchange = "insight.audit.dlx",
            RabbitMqDeadLetterRoutingKey = "audit.outbox.dead"
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        publishExecutor
            .Setup(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<byte[]>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(2, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        await action.Should().NotThrowAsync();
        publishExecutor.Verify(x => x.PublishAsync(
            options.RabbitMqConnectionString,
            options.RabbitMqExchange,
            options.RabbitMqRoutingKey,
            It.IsAny<byte[]>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_RetryAndPublishDeadLetter_When_PublishAlwaysFails()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = "amqp://guest:guest@localhost:5672/",
            RabbitMqExchange = "insight.audit",
            RabbitMqRoutingKey = "audit.outbox",
            PublishRetryCount = 2,
            InitialRetryDelayMilliseconds = 1,
            EnableDeadLetter = true,
            RabbitMqDeadLetterExchange = "insight.audit.dlx",
            RabbitMqDeadLetterRoutingKey = "audit.outbox.dead"
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        publishExecutor
            .SetupSequence(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<byte[]>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("publish-fail"))
            .ThrowsAsync(new InvalidOperationException("publish-fail"))
            .Returns(Task.CompletedTask);
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(3, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
        publishExecutor.Verify(x => x.PublishAsync(
            options.RabbitMqConnectionString,
            options.RabbitMqExchange,
            options.RabbitMqRoutingKey,
            It.IsAny<byte[]>(),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
        publishExecutor.Verify(x => x.PublishAsync(
            options.RabbitMqConnectionString,
            options.RabbitMqDeadLetterExchange,
            options.RabbitMqDeadLetterRoutingKey,
            It.IsAny<byte[]>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
