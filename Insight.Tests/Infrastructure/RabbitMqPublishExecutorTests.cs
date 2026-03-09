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
        Mock<IModel> channel = new();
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

    [Test]
    public async Task Should_DeclareTopologyAndPublish_When_DeadLetterConfigured()
    {
        RabbitMqPublishExecutor executor = new();
        Mock<IConnection> connection = new();
        connection.SetupGet(x => x.IsOpen).Returns(true);
        Mock<IModel> channel = new();
        channel.SetupGet(x => x.IsOpen).Returns(true);
        Mock<IBasicProperties> basicProperties = new();
        basicProperties.SetupProperty(x => x.Persistent);
        channel.Setup(x => x.CreateBasicProperties()).Returns(basicProperties.Object);
        SetPrivateField(executor, "_connection", connection.Object);
        SetPrivateField(executor, "_channel", channel.Object);
        SetPrivateField(executor, "_connectionString", "amqp://mock");
        RabbitMqPublishRequest request = new(
            "amqp://mock",
            "insight.exchange",
            "insight.route",
            "insight.queue",
            "insight.dlx",
            "insight.dead",
            "insight.dead.queue",
            1234,
            [1, 2, 3]);

        await executor.PublishAsync(request, CancellationToken.None);

        channel.Verify(x => x.ExchangeDeclare("insight.exchange", ExchangeType.Direct, true, false, null), Times.Once);
        channel.Verify(x => x.ExchangeDeclare("insight.dlx", ExchangeType.Direct, true, false, null), Times.Once);
        channel.Verify(x => x.QueueDeclare(
            "insight.queue",
            true,
            false,
            false,
            It.Is<IDictionary<string, object>?>(args =>
                args != null
                && args.ContainsKey("x-dead-letter-exchange")
                && args["x-dead-letter-exchange"].ToString() == "insight.dlx"
                && args.ContainsKey("x-dead-letter-routing-key")
                && args["x-dead-letter-routing-key"].ToString() == "insight.dead")), Times.Once);
        channel.Verify(x => x.QueueDeclare("insight.dead.queue", true, false, false, null), Times.Once);
        channel.Verify(x => x.QueueBind("insight.queue", "insight.exchange", "insight.route", null), Times.Once);
        channel.Verify(x => x.QueueBind("insight.dead.queue", "insight.dlx", "insight.dead", null), Times.Once);
        channel.Verify(x => x.ConfirmSelect(), Times.Once);
        channel.Verify(x => x.WaitForConfirmsOrDie(TimeSpan.FromMilliseconds(1234)), Times.Once);
        basicProperties.Object.Persistent.Should().BeTrue();
    }

    [Test]
    public async Task Should_UseDefaultConfirmTimeoutAndEnableConfirmModeOnlyOnce_When_PublishCalledTwice()
    {
        RabbitMqPublishExecutor executor = new();
        Mock<IConnection> connection = new();
        connection.SetupGet(x => x.IsOpen).Returns(true);
        Mock<IModel> channel = new();
        channel.SetupGet(x => x.IsOpen).Returns(true);
        Mock<IBasicProperties> basicProperties = new();
        basicProperties.SetupProperty(x => x.Persistent);
        channel.Setup(x => x.CreateBasicProperties()).Returns(basicProperties.Object);
        SetPrivateField(executor, "_connection", connection.Object);
        SetPrivateField(executor, "_channel", channel.Object);
        SetPrivateField(executor, "_connectionString", "amqp://mock");
        RabbitMqPublishRequest request = new(
            "amqp://mock",
            "insight.exchange",
            "insight.route",
            "insight.queue",
            null,
            null,
            null,
            0,
            [9, 8, 7]);

        await executor.PublishAsync(request, CancellationToken.None);
        await executor.PublishAsync(request, CancellationToken.None);

        channel.Verify(x => x.ExchangeDeclare("insight.exchange", ExchangeType.Direct, true, false, null), Times.Exactly(2));
        channel.Verify(x => x.QueueDeclare("insight.queue", true, false, false, null), Times.Exactly(2));
        channel.Verify(x => x.QueueBind("insight.queue", "insight.exchange", "insight.route", null), Times.Exactly(2));
        channel.Verify(x => x.ConfirmSelect(), Times.Once);
        channel.Verify(x => x.WaitForConfirmsOrDie(TimeSpan.FromMilliseconds(5000)), Times.Exactly(2));
    }

    [Test]
    public async Task Should_DeclareDeadLetterExchangeWithoutRoutingKey()
    {
        RabbitMqPublishExecutor executor = new();
        Mock<IConnection> connection = new();
        connection.SetupGet(x => x.IsOpen).Returns(true);
        Mock<IModel> channel = new();
        channel.SetupGet(x => x.IsOpen).Returns(true);
        Mock<IBasicProperties> basicProperties = new();
        basicProperties.SetupProperty(x => x.Persistent);
        channel.Setup(x => x.CreateBasicProperties()).Returns(basicProperties.Object);
        SetPrivateField(executor, "_connection", connection.Object);
        SetPrivateField(executor, "_channel", channel.Object);
        SetPrivateField(executor, "_connectionString", "amqp://mock");
        RabbitMqPublishRequest request = new(
            "amqp://mock",
            "insight.exchange",
            "insight.route",
            "insight.queue",
            "insight.dlx",
            null,
            null,
            1000,
            [4, 5, 6]);

        await executor.PublishAsync(request, CancellationToken.None);

        channel.Verify(x => x.ExchangeDeclare("insight.dlx", ExchangeType.Direct, true, false, null), Times.Once);
        channel.Verify(x => x.QueueDeclare(
            "insight.queue",
            true,
            false,
            false,
            It.Is<IDictionary<string, object>?>(args =>
                args != null
                && args.ContainsKey("x-dead-letter-exchange")
                && !args.ContainsKey("x-dead-letter-routing-key"))), Times.Once);
        channel.Verify(x => x.QueueBind("insight.queue", "insight.exchange", "insight.route", null), Times.Once);
        channel.Verify(x => x.QueueBind("insight.queue", "insight.dlx", It.IsAny<string>(), null), Times.Never);
    }

    [Test]
    public async Task Should_CreateDefaultDeadLetterQueue_When_NotProvided()
    {
        RabbitMqPublishExecutor executor = new();
        Mock<IConnection> connection = new();
        connection.SetupGet(x => x.IsOpen).Returns(true);
        Mock<IModel> channel = new();
        channel.SetupGet(x => x.IsOpen).Returns(true);
        Mock<IBasicProperties> basicProperties = new();
        basicProperties.SetupProperty(x => x.Persistent);
        channel.Setup(x => x.CreateBasicProperties()).Returns(basicProperties.Object);
        SetPrivateField(executor, "_connection", connection.Object);
        SetPrivateField(executor, "_channel", channel.Object);
        SetPrivateField(executor, "_connectionString", "amqp://mock");
        RabbitMqPublishRequest request = new(
            "amqp://mock",
            "insight.exchange",
            "insight.route",
            "insight.queue",
            "insight.dlx",
            "insight.dead",
            null,
            1000,
            [7, 8, 9]);

        await executor.PublishAsync(request, CancellationToken.None);

        channel.Verify(x => x.QueueDeclare(
            "insight.queue.dead",
            true,
            false,
            false,
            It.IsAny<IDictionary<string, object>?>()), Times.Once);
        channel.Verify(x => x.QueueBind("insight.queue.dead", "insight.dlx", "insight.dead", null), Times.Once);
    }

    [Test]
    public async Task Should_ThrowException_When_CancellationRequestedAfterPublish()
    {
        RabbitMqPublishExecutor executor = new();
        Mock<IConnection> connection = new();
        connection.SetupGet(x => x.IsOpen).Returns(true);
        Mock<IModel> channel = new();
        channel.SetupGet(x => x.IsOpen).Returns(true);
        Mock<IBasicProperties> basicProperties = new();
        basicProperties.SetupProperty(x => x.Persistent);
        channel.Setup(x => x.CreateBasicProperties()).Returns(basicProperties.Object);
        SetPrivateField(executor, "_connection", connection.Object);
        SetPrivateField(executor, "_channel", channel.Object);
        SetPrivateField(executor, "_connectionString", "amqp://mock");
        using CancellationTokenSource cancellationTokenSource = new();
        channel
            .Setup(x => x.BasicPublish(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<IBasicProperties>(), It.IsAny<ReadOnlyMemory<byte>>()))
            .Callback(() => cancellationTokenSource.Cancel());
        RabbitMqPublishRequest request = new(
            "amqp://mock",
            "insight.exchange",
            "insight.route",
            "insight.queue",
            null,
            null,
            null,
            1000,
            [7, 8, 9]);

        Func<Task> action = () => executor.PublishAsync(request, cancellationTokenSource.Token);

        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    private static void SetPrivateField(RabbitMqPublishExecutor executor, string fieldName, object? value)
    {
        FieldInfo fieldInfo = typeof(RabbitMqPublishExecutor).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)!;
        fieldInfo.SetValue(executor, value);
    }
}
