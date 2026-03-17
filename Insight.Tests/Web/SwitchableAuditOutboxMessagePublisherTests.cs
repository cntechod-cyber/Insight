using FluentAssertions;
using Insight.Application.Modules.FeatureFlags.Models.Outbox;
using Insight.Infrastructure.Modules.AuditOutbox.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class SwitchableAuditOutboxMessagePublisherTests
{
    [Test]
    public async Task Should_UseRabbitMqPublisher_When_ProviderIsRabbitMq()
    {
        InMemoryAuditOutboxMessageQueue queue = new();
        var logger = new Mock<ILogger<SwitchableAuditOutboxMessagePublisher>>();
        var options = Options.Create(new AuditMessageQueueOptions { Provider = "RabbitMQ" });
        var rabbitPublisher = new Mock<IRabbitMqAuditOutboxMessagePublisher>();
        rabbitPublisher
            .Setup(x => x.PublishAsync(It.IsAny<AuditOutboxMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var publisher = new SwitchableAuditOutboxMessagePublisher(queue, logger.Object, options, rabbitPublisher.Object);
        var message = new AuditOutboxMessage(1, "evt", "{}", DateTime.UtcNow);

        await publisher.PublishAsync(message, CancellationToken.None);

        rabbitPublisher.Verify(x => x.PublishAsync(It.IsAny<AuditOutboxMessage>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_FallbackToMemory_When_RabbitMqPublisherMissing()
    {
        InMemoryAuditOutboxMessageQueue queue = new();
        var logger = new Mock<ILogger<SwitchableAuditOutboxMessagePublisher>>();
        var options = Options.Create(new AuditMessageQueueOptions { Provider = "RabbitMQ" });
        var publisher = new SwitchableAuditOutboxMessagePublisher(queue, logger.Object, options);
        var message = new AuditOutboxMessage(2, "evt", "{}", DateTime.UtcNow);

        await publisher.PublishAsync(message, CancellationToken.None);

        using CancellationTokenSource cts = new(TimeSpan.FromSeconds(2));
        await using IAsyncEnumerator<AuditOutboxMessage> enumerator = queue.ConsumeAsync(cts.Token).GetAsyncEnumerator(cts.Token);
        bool moved = await enumerator.MoveNextAsync();
        moved.Should().BeTrue();
        enumerator.Current.Should().BeEquivalentTo(message);
    }

    [Test]
    public async Task Should_UseMemoryQueue_When_ProviderIsMemory()
    {
        InMemoryAuditOutboxMessageQueue queue = new();
        var logger = new Mock<ILogger<SwitchableAuditOutboxMessagePublisher>>();
        var options = Options.Create(new AuditMessageQueueOptions { Provider = "Memory" });
        var publisher = new SwitchableAuditOutboxMessagePublisher(queue, logger.Object, options);
        var message = new AuditOutboxMessage(3, "evt", "{}", DateTime.UtcNow);

        await publisher.PublishAsync(message, CancellationToken.None);

        using CancellationTokenSource cts = new(TimeSpan.FromSeconds(2));
        await using IAsyncEnumerator<AuditOutboxMessage> enumerator = queue.ConsumeAsync(cts.Token).GetAsyncEnumerator(cts.Token);
        bool moved = await enumerator.MoveNextAsync();
        moved.Should().BeTrue();
        enumerator.Current.Should().BeEquivalentTo(message);
    }

    [Test]
    public async Task Should_FallbackToMemoryQueue_When_RabbitMqPublishFails()
    {
        InMemoryAuditOutboxMessageQueue queue = new();
        var logger = new Mock<ILogger<SwitchableAuditOutboxMessagePublisher>>();
        var options = Options.Create(new AuditMessageQueueOptions { Provider = "RabbitMQ" });
        var rabbitPublisher = new Mock<IRabbitMqAuditOutboxMessagePublisher>();
        AuditOutboxMessage message = new(4, "evt", "{}", DateTime.UtcNow);
        rabbitPublisher
            .Setup(x => x.PublishAsync(message, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("rabbitmq down"));
        var publisher = new SwitchableAuditOutboxMessagePublisher(queue, logger.Object, options, rabbitPublisher.Object);

        await publisher.PublishAsync(message, CancellationToken.None);

        using CancellationTokenSource cts = new(TimeSpan.FromSeconds(2));
        await using IAsyncEnumerator<AuditOutboxMessage> enumerator = queue.ConsumeAsync(cts.Token).GetAsyncEnumerator(cts.Token);
        bool moved = await enumerator.MoveNextAsync();
        moved.Should().BeTrue();
        enumerator.Current.Should().BeEquivalentTo(message);
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("已回退到内存队列")),
                It.IsAny<InvalidOperationException>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}


