using FluentAssertions;
using Insight.Application.Modules.FeatureFlags.Models.Outbox;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Infrastructure.Modules.AuditOutbox.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Models;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services.Messaging;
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
    public async Task Should_ThrowException_When_ExchangeMissing()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = "amqp://guest:guest@localhost:5672/",
            RabbitMqExchange = " ",
            RabbitMqRoutingKey = "audit.outbox",
            RabbitMqQueue = "insight.audit.queue",
            RabbitMqConfirmTimeoutMilliseconds = 5000
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        Mock<IRabbitMqPublisherTelemetry> telemetry = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object, telemetry.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(10, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task Should_ThrowException_When_RoutingKeyMissing()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = "amqp://guest:guest@localhost:5672/",
            RabbitMqExchange = "insight.audit",
            RabbitMqRoutingKey = " ",
            RabbitMqQueue = "insight.audit.queue",
            RabbitMqConfirmTimeoutMilliseconds = 5000
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        Mock<IRabbitMqPublisherTelemetry> telemetry = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object, telemetry.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(11, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task Should_ThrowException_When_QueueMissing()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = "amqp://guest:guest@localhost:5672/",
            RabbitMqExchange = "insight.audit",
            RabbitMqRoutingKey = "audit.outbox",
            RabbitMqQueue = " ",
            RabbitMqConfirmTimeoutMilliseconds = 5000
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        Mock<IRabbitMqPublisherTelemetry> telemetry = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object, telemetry.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(12, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task Should_ThrowException_When_ConfirmTimeoutInvalid()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = "amqp://guest:guest@localhost:5672/",
            RabbitMqExchange = "insight.audit",
            RabbitMqRoutingKey = "audit.outbox",
            RabbitMqQueue = "insight.audit.queue",
            RabbitMqConfirmTimeoutMilliseconds = 0
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        Mock<IRabbitMqPublisherTelemetry> telemetry = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object, telemetry.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(13, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task Should_ThrowException_When_DeadLetterExchangeMissing()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = "amqp://guest:guest@localhost:5672/",
            RabbitMqExchange = "insight.audit",
            RabbitMqRoutingKey = "audit.outbox",
            RabbitMqQueue = "insight.audit.queue",
            RabbitMqConfirmTimeoutMilliseconds = 5000,
            EnableDeadLetter = true,
            RabbitMqDeadLetterExchange = " ",
            RabbitMqDeadLetterRoutingKey = "audit.outbox.dead",
            RabbitMqDeadLetterQueue = "insight.audit.dead.queue"
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        Mock<IRabbitMqPublisherTelemetry> telemetry = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object, telemetry.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(14, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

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
    public async Task Should_PublishWithoutDeadLetterFields_When_Disabled()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = "amqp://guest:guest@localhost:5672/",
            RabbitMqExchange = "insight.audit",
            RabbitMqRoutingKey = "audit.outbox",
            RabbitMqQueue = "insight.audit.queue",
            RabbitMqConfirmTimeoutMilliseconds = 5000,
            PublishRetryCount = 1,
            InitialRetryDelayMilliseconds = 1,
            EnableDeadLetter = false,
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

        await publisher.PublishAsync(new AuditOutboxMessage(4, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        publishExecutor.Verify(x => x.PublishAsync(
            It.Is<RabbitMqPublishRequest>(request =>
                request.DeadLetterExchange == null
                && request.DeadLetterRoutingKey == null
                && request.DeadLetterQueue == null),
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

    [Test]
    public async Task Should_RecordDeadLetterFailure_When_DeadLetterPublishFails()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = "amqp://guest:guest@localhost:5672/",
            RabbitMqExchange = "insight.audit",
            RabbitMqRoutingKey = "audit.outbox",
            RabbitMqQueue = "insight.audit.queue",
            RabbitMqConfirmTimeoutMilliseconds = 5000,
            PublishRetryCount = 1,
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
            .ThrowsAsync(new InvalidOperationException("deadletter-fail"));
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        Mock<IRabbitMqPublisherTelemetry> telemetry = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object, telemetry.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(5, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
        telemetry.Verify(x => x.RecordDeadLetterFailure(), Times.Once);
    }

    [Test]
    public async Task Should_RetryThenSucceed_When_PublishEventuallySucceeds()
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
            EnableDeadLetter = false
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        publishExecutor
            .SetupSequence(x => x.PublishAsync(
                It.IsAny<RabbitMqPublishRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("publish-fail"))
            .Returns(Task.CompletedTask);
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        Mock<IRabbitMqPublisherTelemetry> telemetry = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object, telemetry.Object);

        await publisher.PublishAsync(new AuditOutboxMessage(6, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        publishExecutor.Verify(x => x.PublishAsync(It.IsAny<RabbitMqPublishRequest>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        telemetry.Verify(x => x.RecordPublishRetry(), Times.Once);
        telemetry.Verify(x => x.RecordPublishSuccess(), Times.Once);
        telemetry.Verify(x => x.RecordPublishFailure(), Times.Never);
    }

    [Test]
    public async Task Should_RecordFailure_When_DeadLetterDisabled()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = "amqp://guest:guest@localhost:5672/",
            RabbitMqExchange = "insight.audit",
            RabbitMqRoutingKey = "audit.outbox",
            RabbitMqQueue = "insight.audit.queue",
            RabbitMqConfirmTimeoutMilliseconds = 5000,
            PublishRetryCount = 1,
            InitialRetryDelayMilliseconds = 1,
            EnableDeadLetter = false
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        publishExecutor
            .Setup(x => x.PublishAsync(
                It.IsAny<RabbitMqPublishRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("publish-fail"));
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        Mock<IRabbitMqPublisherTelemetry> telemetry = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(publishExecutor.Object, Options.Create(options), logger.Object, telemetry.Object);

        Func<Task> action = () => publisher.PublishAsync(new AuditOutboxMessage(7, "evt", "{}", DateTime.UtcNow), CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
        telemetry.Verify(x => x.RecordPublishFailure(), Times.Once);
        telemetry.Verify(x => x.RecordDeadLetterSuccess(), Times.Never);
    }

    [Test]
    public async Task Should_RunRealRecoveryAction_When_PublisherRecoveryRequested()
    {
        AuditMessageQueueOptions options = new()
        {
            Provider = "RabbitMQ",
            RabbitMqConnectionString = "amqp://guest:guest@localhost:5672/",
            RabbitMqExchange = "insight.audit",
            RabbitMqRoutingKey = "audit.outbox",
            RabbitMqQueue = "insight.audit.queue",
            RabbitMqConfirmTimeoutMilliseconds = 5000,
            PublishRetryCount = 1,
            InitialRetryDelayMilliseconds = 1,
            EnableDeadLetter = false
        };
        Mock<IRabbitMqPublishExecutor> publishExecutor = new();
        publishExecutor
            .Setup(x => x.ProbeAsync(options.RabbitMqConnectionString, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Mock<ILogger<RabbitMqAuditOutboxMessagePublisher>> logger = new();
        Mock<IRabbitMqPublisherTelemetry> telemetry = new();
        InMemoryComponentRecoveryRegistry recoveryRegistry = new();
        RabbitMqAuditOutboxMessagePublisher publisher = new(
            publishExecutor.Object,
            Options.Create(options),
            logger.Object,
            telemetry.Object,
            null,
            null,
            recoveryRegistry);
        ComponentRecoveryExecutor executor = new(recoveryRegistry);

        ComponentRecoveryResult? result = await executor.TryRecoverAsync("RabbitMqAuditOutboxMessagePublisher", CancellationToken.None);

        result.Should().NotBeNull();
        result!.Succeeded.Should().BeTrue();
        result.Verified.Should().BeTrue();
        result.Detail.Should().Contain("probe succeeded");
        publishExecutor.Verify(x => x.ProbeAsync(options.RabbitMqConnectionString, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}


