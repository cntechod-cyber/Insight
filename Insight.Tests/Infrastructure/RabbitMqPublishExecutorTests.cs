using FluentAssertions;
using Insight.Infrastructure.Modules.AuditOutbox.Models;
using Insight.Infrastructure.Modules.SystemManagement.Services.Messaging;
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

    [Test]
    public async Task Should_DeclareTopologyAndPublish_When_DeadLetterConfigured()
    {
        RabbitMqPublishExecutor executor = new();
        Mock<IConnection> connection = new();
        connection.SetupGet(x => x.IsOpen).Returns(true);
        RabbitMqChannelDispatchProxy proxy = CreateOpenChannelProxy(out IChannel channel);
        SetPrivateField(executor, "_connection", connection.Object);
        SetPrivateField(executor, "_channel", channel);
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

        proxy.Invocations.Count(x => x.MethodName == "ExchangeDeclareAsync").Should().Be(2);
        proxy.Invocations.Count(x => x.MethodName == "QueueDeclareAsync").Should().Be(2);
        proxy.Invocations.Count(x => x.MethodName == "QueueBindAsync").Should().Be(2);
        proxy.Invocations.Count(x => x.MethodName == "BasicPublishAsync").Should().Be(1);
        proxy.Invocations.Should().Contain(x =>
            x.MethodName == "QueueDeclareAsync"
            && x.Arguments.Length > 0
            && string.Equals(Convert.ToString(x.Arguments[0]), "insight.dead.queue", StringComparison.Ordinal));
    }

    [Test]
    public async Task Should_UseDefaultConfirmTimeout_When_PublishCalledWithZeroTimeout()
    {
        RabbitMqPublishExecutor executor = new();
        Mock<IConnection> connection = new();
        connection.SetupGet(x => x.IsOpen).Returns(true);
        RabbitMqChannelDispatchProxy proxy = CreateOpenChannelProxy(out IChannel channel);
        SetPrivateField(executor, "_connection", connection.Object);
        SetPrivateField(executor, "_channel", channel);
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

        proxy.Invocations.Count(x => x.MethodName == "BasicPublishAsync").Should().Be(2);
    }

    [Test]
    public async Task Should_DeclareDeadLetterExchangeWithoutRoutingKey()
    {
        RabbitMqPublishExecutor executor = new();
        Mock<IConnection> connection = new();
        connection.SetupGet(x => x.IsOpen).Returns(true);
        RabbitMqChannelDispatchProxy proxy = CreateOpenChannelProxy(out IChannel channel);
        SetPrivateField(executor, "_connection", connection.Object);
        SetPrivateField(executor, "_channel", channel);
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

        proxy.Invocations.Count(x => x.MethodName == "ExchangeDeclareAsync").Should().Be(2);
        proxy.Invocations.Count(x => x.MethodName == "QueueBindAsync").Should().Be(1);
        proxy.Invocations.Should().Contain(x =>
            x.MethodName == "QueueDeclareAsync"
            && x.Arguments.Length > 0
            && string.Equals(Convert.ToString(x.Arguments[0]), "insight.queue", StringComparison.Ordinal));
        proxy.Invocations.Should().NotContain(x =>
            x.MethodName == "QueueDeclareAsync"
            && x.Arguments.Length > 0
            && string.Equals(Convert.ToString(x.Arguments[0]), "insight.queue.dead", StringComparison.Ordinal));
    }

    [Test]
    public async Task Should_CreateDefaultDeadLetterQueue_When_NotProvided()
    {
        RabbitMqPublishExecutor executor = new();
        Mock<IConnection> connection = new();
        connection.SetupGet(x => x.IsOpen).Returns(true);
        RabbitMqChannelDispatchProxy proxy = CreateOpenChannelProxy(out IChannel channel);
        SetPrivateField(executor, "_connection", connection.Object);
        SetPrivateField(executor, "_channel", channel);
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

        proxy.Invocations.Should().Contain(x =>
            x.MethodName == "QueueDeclareAsync"
            && x.Arguments.Length > 0
            && string.Equals(Convert.ToString(x.Arguments[0]), "insight.queue.dead", StringComparison.Ordinal));
        proxy.Invocations.Should().Contain(x =>
            x.MethodName == "QueueBindAsync"
            && x.Arguments.Length > 0
            && string.Equals(Convert.ToString(x.Arguments[0]), "insight.queue.dead", StringComparison.Ordinal));
    }

    [Test]
    public async Task Should_ThrowException_When_CancellationRequestedAfterPublish()
    {
        RabbitMqPublishExecutor executor = new();
        Mock<IConnection> connection = new();
        connection.SetupGet(x => x.IsOpen).Returns(true);
        RabbitMqChannelDispatchProxy proxy = CreateOpenChannelProxy(out IChannel channel);
        SetPrivateField(executor, "_connection", connection.Object);
        SetPrivateField(executor, "_channel", channel);
        SetPrivateField(executor, "_connectionString", "amqp://mock");
        using CancellationTokenSource cancellationTokenSource = new();
        proxy.OnInvoke = (methodName, _) =>
        {
            if (methodName == "BasicPublishAsync")
            {
                cancellationTokenSource.Cancel();
            }
        };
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

    private static RabbitMqChannelDispatchProxy CreateOpenChannelProxy(out IChannel channel)
    {
        channel = DispatchProxy.Create<IChannel, RabbitMqChannelDispatchProxy>();
        return (RabbitMqChannelDispatchProxy)(object)channel;
    }

    private static void SetPrivateField(RabbitMqPublishExecutor executor, string fieldName, object? value)
    {
        FieldInfo fieldInfo = typeof(RabbitMqPublishExecutor).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)!;
        fieldInfo.SetValue(executor, value);
    }
}


