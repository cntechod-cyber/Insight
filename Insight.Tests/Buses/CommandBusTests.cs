using FluentAssertions;
using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Services;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Tests.Modules.Orders.Commands;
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
        ServiceCollection services = new();
        Mock<ICommandHandler<TestCommand, string>> handler = new();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<string>.Success("ok"));
        services.AddSingleton(handler.Object);
        services.AddTransient<ICommandBus, CommandBus>();

        ServiceProvider provider = services.BuildServiceProvider();
        ICommandBus bus = provider.GetRequiredService<ICommandBus>();
        IResult<string> result = await bus.SendAsync<TestCommand, string>(new TestCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("ok");
    }

    /// <summary>
    /// 测试命令总线发送无返回值命令。
    /// </summary>
    [Test]
    public async Task Should_SendCommandWithoutResult_When_HandlerRegistered()
    {
        ServiceCollection services = new();
        Mock<ICommandHandlerVoid<TestVoidCommand>> handler = new();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestVoidCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SuccessResult());
        services.AddSingleton(handler.Object);
        services.AddTransient<ICommandBus, CommandBus>();

        ServiceProvider provider = services.BuildServiceProvider();
        ICommandBus bus = provider.GetRequiredService<ICommandBus>();
        await bus.SendAsync(new TestVoidCommand(), CancellationToken.None);

        handler.Verify(h => h.HandleAsync(It.IsAny<TestVoidCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// 测试命令为空时抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowException_When_CommandIsNull()
    {
        ServiceCollection services = new();
        services.AddTransient<ICommandBus, CommandBus>();
        ServiceProvider provider = services.BuildServiceProvider();
        ICommandBus bus = provider.GetRequiredService<ICommandBus>();

        Func<Task> action = async () => await bus.SendAsync<TestCommand, string>(null!, CancellationToken.None);
        await action.Should().ThrowAsync<ArgumentNullException>();
    }

    /// <summary>
    /// 测试命令总线会通过管道调度器执行请求。
    /// </summary>
    [Test]
    public async Task Should_UsePipelineDispatcher_When_DispatcherProvided()
    {
        ServiceCollection services = new();
        Mock<ICommandHandler<TestCommand, string>> handler = new();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<string>.Success("ok"));
        services.AddSingleton(handler.Object);

        ServiceProvider provider = services.BuildServiceProvider();
        Mock<IPipelineDispatcher> dispatcher = new();
        dispatcher
            .Setup(x => x.DispatchAsync<TestCommand, IResult<string>>(
                It.IsAny<TestCommand>(),
                It.IsAny<Func<CancellationToken, Task<IResult<string>>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<string>.Success("ok"));
        CommandBus bus = new(provider, dispatcher.Object);

        IResult<string> result = await bus.SendAsync<TestCommand, string>(new TestCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        dispatcher.Verify(x => x.DispatchAsync<TestCommand, IResult<string>>(
            It.IsAny<TestCommand>(),
            It.IsAny<Func<CancellationToken, Task<IResult<string>>>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// 测试命令总线在未配置管道时也能返回结果。
    /// </summary>
    [Test]
    public async Task Should_ReturnTypedResult_When_HandlerExecutedWithoutPipeline()
    {
        ServiceCollection services = new();
        Mock<ICommandHandler<TestCommand, string>> handler = new();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<string>.Success("ok"));
        services.AddSingleton(handler.Object);

        ServiceProvider provider = services.BuildServiceProvider();
        CommandBus bus = new(provider);

        IResult<string> result = await bus.SendAsync<TestCommand, string>(new TestCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("ok");
    }

    /// <summary>
    /// 测试命令总线会为总线和模块上报运行时健康进度。
    /// </summary>
    [Test]
    public async Task Should_ReportRuntimeHealthForBusAndModule_When_ModuleCommandHandled()
    {
        ServiceCollection services = new();
        Mock<ICommandHandler<OrdersModuleCommand, string>> handler = new();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<OrdersModuleCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<string>.Success("ok"));
        services.AddSingleton(handler.Object);

        ServiceProvider provider = services.BuildServiceProvider();
        FrozenTimeProvider timeProvider = new();
        timeProvider.Freeze(new DateTime(2026, 3, 17, 3, 0, 0, DateTimeKind.Utc));
        InMemoryRuntimeComponentHealthRegistry runtimeRegistry = new();
        IRuntimeComponentHealthRegistry registry = runtimeRegistry;
        CommandBus bus = new(provider, null, registry, timeProvider);

        await bus.SendAsync<OrdersModuleCommand, string>(new OrdersModuleCommand(), CancellationToken.None);

        runtimeRegistry.GetSnapshots().Should().Contain(item =>
            item.ComponentName == "CommandBus"
            && item.ComponentType == RuntimeComponentType.BusPipeline
            && item.State == RuntimeComponentState.Healthy);
        runtimeRegistry.GetSnapshots().Should().Contain(item =>
            item.ComponentName == "Module:Orders"
            && item.ComponentType == RuntimeComponentType.Module
            && item.State == RuntimeComponentState.Healthy);
    }
}
