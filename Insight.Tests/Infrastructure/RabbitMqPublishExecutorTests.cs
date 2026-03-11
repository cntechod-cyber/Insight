using FluentAssertions;
using Insight.Infrastructure.Models;
using Insight.Infrastructure.Services.Messaging;
using Moq;
using NUnit.Framework;
using RabbitMQ.Client;
using System.Reflection;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class RabbitMqPublishExecutorTests
{
    [Test]
    public void Should_ThrowException_When_PublishRequestIsNull()
    {
        RabbitMqPublishExecutor executor = new();

        Func<Task> action = () => executor.PublishAsync(null!, CancellationToken.None);

        action.Should().ThrowAsync<ArgumentNullException>();
    }

    [Test]
    public void Should_ThrowException_When_CancellationRequestedBeforePublish()
    {
        RabbitMqPublishExecutor executor = new();
        CancellationToken cancellationToken = new(canceled: true);
        RabbitMqPublishRequest request = new(
            "amqp://guest:guest@localhost:5672/",
            "insight.exchange",
            "insight.route",
            "insight.queue",
            null,
            null,
            null,
            5000,
            [1]);

        Func<Task> action = () => executor.PublishAsync(request, cancellationToken);

        action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Test]
    public void Should_ThrowException_When_ProbeConnectionStringMissing()
    {
        RabbitMqPublishExecutor executor = new();

        Func<Task> action = () => executor.ProbeAsync(" ", CancellationToken.None);

        action.Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public void Should_ThrowException_When_CancellationRequestedBeforeProbe()
    {
        RabbitMqPublishExecutor executor = new();
        CancellationToken cancellationToken = new(canceled: true);

        Func<Task> action = () => executor.ProbeAsync("amqp://guest:guest@localhost:5672/", cancellationToken);

        action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Test]
    public void Should_ThrowException_When_DisposedBeforeProbe()
    {
        RabbitMqPublishExecutor executor = new();
        executor.Dispose();

        Func<Task> action = () => executor.ProbeAsync("amqp://guest:guest@localhost:5672/", CancellationToken.None);

        action.Should().ThrowAsync<ObjectDisposedException>();
    }

    [Test]
    public async Task Should_DisposeInnerResources_When_DisposeCalled()
    {
        RabbitMqPublishExecutor executor = new();
        Mock<IConnection> connection = new();
        Mock<IChannel> channel = new();
        SetPrivateField(executor, "_connection", connection.Object);
        SetPrivateField(executor, "_channel", channel.Object);

        executor.Dispose();

        channel.Verify(x => x.Dispose(), Times.Once);
        connection.Verify(x => x.Dispose(), Times.Once);
        await FluentActions.Invoking(() => executor.ProbeAsync("amqp://guest:guest@localhost:5672/", CancellationToken.None))
            .Should().ThrowAsync<ObjectDisposedException>();
    }

    [Test]
    public void Should_ThrowException_When_DisposedBeforePublish()
    {
        RabbitMqPublishExecutor executor = new();
        executor.Dispose();
        RabbitMqPublishRequest request = new(
            "amqp://guest:guest@localhost:5672/",
            "insight.exchange",
            "insight.route",
            "insight.queue",
            null,
            null,
            null,
            5000,
            [1]);

        Func<Task> action = () => executor.PublishAsync(request, CancellationToken.None);

        action.Should().ThrowAsync<ObjectDisposedException>();
    }

    private static void SetPrivateField(RabbitMqPublishExecutor executor, string fieldName, object? value)
    {
        FieldInfo fieldInfo = typeof(RabbitMqPublishExecutor).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)!;
        fieldInfo.SetValue(executor, value);
    }
}
