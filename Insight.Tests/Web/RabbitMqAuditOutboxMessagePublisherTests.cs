using FluentAssertions;
using Insight.Web.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Interfaces;
using Insight.Infrastructure.Services.Messaging;
using Insight.Application.Models.Outbox;
using Insight.Infrastructure.Models;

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
            RabbitMqQueue = "insight.audit.queue",
            RabbitMqConfirmTimeoutMilliseconds = 5000,
            EnableDeadLetter = false
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        Mock<IRabbitMqPublisherTelemetry> telemetry = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object, telemetry.Object);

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
            RabbitMqQueue = "insight.audit.queue",
            RabbitMqConfirmTimeoutMilliseconds = 5000,
            PublishRetryCount = 3,
            InitialRetryDelayMilliseconds = 1,
            EnableDeadLetter = true,
            RabbitMqDeadLetterExchange = "insight.audit.dlx",
            RabbitMqDeadLetterRoutingKey = "audit.outbox.dead",
            RabbitMqDeadLetterQueue = "insight.audit.dead.queue"
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        publishExecutor
            .Setup(x => x.PublishAsync(
                It.IsAny<RabbitMqPublishRequest>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        Mock<IRabbitMqPublisherTelemetry> telemetry = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object, telemetry.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(2, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        await action.Should().NotThrowAsync();
        publishExecutor.Verify(x => x.PublishAsync(
            It.Is<RabbitMqPublishRequest>(request =>
                request.ConnectionString == options.RabbitMqConnectionString
                && request.Exchange == options.RabbitMqExchange
                && request.RoutingKey == options.RabbitMqRoutingKey
                && request.Queue == options.RabbitMqQueue
                && request.ConfirmTimeoutMilliseconds == options.RabbitMqConfirmTimeoutMilliseconds),
            It.IsAny<CancellationToken>()), Times.Once);
        telemetry.Verify(x => x.RecordPublishSuccess(), Times.Once);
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
            RabbitMqQueue = "insight.audit.queue",
            RabbitMqConfirmTimeoutMilliseconds = 5000,
            PublishRetryCount = 2,
            InitialRetryDelayMilliseconds = 1,
            EnableDeadLetter = true,
            RabbitMqDeadLetterExchange = "insight.audit.dlx",
            RabbitMqDeadLetterRoutingKey = "audit.outbox.dead",
            RabbitMqDeadLetterQueue = "insight.audit.dead.queue"
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        publishExecutor
            .SetupSequence(x => x.PublishAsync(
                It.IsAny<RabbitMqPublishRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("publish-fail"))
            .ThrowsAsync(new InvalidOperationException("publish-fail"))
            .Returns(Task.CompletedTask);
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        Mock<IRabbitMqPublisherTelemetry> telemetry = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object, telemetry.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(3, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
        publishExecutor.Verify(x => x.PublishAsync(
            It.Is<RabbitMqPublishRequest>(request =>
                request.Exchange == options.RabbitMqExchange
                && request.RoutingKey == options.RabbitMqRoutingKey),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
        publishExecutor.Verify(x => x.PublishAsync(
            It.Is<RabbitMqPublishRequest>(request =>
                request.Exchange == options.RabbitMqDeadLetterExchange
                && request.RoutingKey == options.RabbitMqDeadLetterRoutingKey
                && request.Queue == options.RabbitMqDeadLetterQueue),
            It.IsAny<CancellationToken>()), Times.Once);
        telemetry.Verify(x => x.RecordPublishRetry(), Times.Once);
        telemetry.Verify(x => x.RecordPublishFailure(), Times.Once);
        telemetry.Verify(x => x.RecordDeadLetterSuccess(), Times.Once);
    }
}
