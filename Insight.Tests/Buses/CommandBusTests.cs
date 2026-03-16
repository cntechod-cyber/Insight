// @file command-bus-tests.cs
// @description 命令总线单元测试。

using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Services;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Buses;

/// <summary>
/// 命令总线测试。
/// </summary>
[TestFixture]
public class CommandBusTests
{
    /// <summary>
    /// 测试命令总线发送有返回值命令。
    /// </summary>
    [Test]
    public async Task Should_SendCommandAndReturnResult_When_HandlerRegistered()
    {
        var services = new ServiceCollection();
        var handler = new Mock<ICommandHandler<TestCommand, string>>();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Insight.Shared.Results.Models.Result<string>.Success("ok"));
        services.AddSingleton(handler.Object);
        services.AddTransient<ICommandBus, CommandBus>();

        var provider = services.BuildServiceProvider();
        var bus = provider.GetRequiredService<ICommandBus>();
        var result = await bus.SendAsync<TestCommand, string>(new TestCommand(), CancellationToken.None);
        var typedResult = result as IResult<string>;

        typedResult.Should().NotBeNull();
        typedResult!.IsSuccess.Should().BeTrue();
        typedResult.Value.Should().Be("ok");
    }

    /// <summary>
    /// 测试命令总线发送无返回值命令。
    /// </summary>
    [Test]
    public async Task Should_SendCommandWithoutResult_When_HandlerRegistered()
    {
        var services = new ServiceCollection();
        var handler = new Mock<ICommandHandlerVoid<TestVoidCommand>>();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestVoidCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Insight.Shared.Results.Models.SuccessResult());
        services.AddSingleton(handler.Object);
        services.AddTransient<ICommandBus, CommandBus>();

        var provider = services.BuildServiceProvider();
        var bus = provider.GetRequiredService<ICommandBus>();
        await bus.SendAsync(new TestVoidCommand(), CancellationToken.None);

        handler.Verify(h => h.HandleAsync(It.IsAny<TestVoidCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// 测试命令为空时抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowException_When_CommandIsNull()
    {
        var services = new ServiceCollection();
        services.AddTransient<ICommandBus, CommandBus>();
        var provider = services.BuildServiceProvider();
        var bus = provider.GetRequiredService<ICommandBus>();

        var action = async () => await bus.SendAsync<TestCommand, string>(null!, CancellationToken.None);
        await action.Should().ThrowAsync<ArgumentNullException>();
    }

    /// <summary>
    /// 测试命令总线会通过管道调度器执行请求。
    /// </summary>
    [Test]
    public async Task Should_UsePipelineDispatcher_When_DispatcherProvided()
    {
        var services = new ServiceCollection();
        var handler = new Mock<ICommandHandler<TestCommand, string>>();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Insight.Shared.Results.Models.Result<string>.Success("ok"));
        services.AddSingleton(handler.Object);

        var provider = services.BuildServiceProvider();
        var dispatcher = new Mock<IPipelineDispatcher>();
        dispatcher
            .Setup(x => x.DispatchAsync<TestCommand, IResult<string>>(
                It.IsAny<TestCommand>(),
                It.IsAny<Func<CancellationToken, Task<IResult<string>>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Insight.Shared.Results.Models.Result<string>.Success("ok"));
        var bus = new CommandBus(provider, dispatcher.Object);

        var result = await bus.SendAsync<TestCommand, string>(new TestCommand(), CancellationToken.None);
        var typedResult = result as IResult<string>;

        typedResult.Should().NotBeNull();
        dispatcher.Verify(x => x.DispatchAsync<TestCommand, IResult<string>>(
            It.IsAny<TestCommand>(),
            It.IsAny<Func<CancellationToken, Task<IResult<string>>>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_ReturnTypedResult_When_HandlerExecutedWithoutPipeline()
    {
        var services = new ServiceCollection();
        var handler = new Mock<ICommandHandler<TestCommand, string>>();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<string>.Success("ok"));
        services.AddSingleton(handler.Object);

        var provider = services.BuildServiceProvider();
        var bus = new CommandBus(provider);

        IResult<string> result = await bus.SendAsync<TestCommand, string>(new TestCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("ok");
    }
}


