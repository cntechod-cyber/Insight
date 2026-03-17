using FluentAssertions;
using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Services;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Time.Implementations;
using Insight.Tests.Modules.Orders.Queries;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Buses;

/// <summary>
/// 查询总线测试。
/// </summary>
[TestFixture]
public class QueryBusTests
{
    /// <summary>
    /// 测试查询总线返回成功结果。
    /// </summary>
    [Test]
    public async Task Should_ReturnValue_When_QueryResultIsSuccess()
    {
        ServiceCollection services = new();
        Mock<IQueryHandler<TestQuery, string>> handler = new();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Insight.Shared.Results.Models.Result<string>.Success("value"));
        services.AddSingleton(handler.Object);
        services.AddTransient<IQueryBus, QueryBus>();

        ServiceProvider provider = services.BuildServiceProvider();
        IQueryBus bus = provider.GetRequiredService<IQueryBus>();
        string? result = await bus.SendAsync<TestQuery, string>(new TestQuery(), CancellationToken.None);

        result.Should().Be("value");
    }

    /// <summary>
    /// 测试查询结果失败时抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowException_When_QueryResultFailed()
    {
        ServiceCollection services = new();
        Mock<IQueryHandler<TestQuery, string>> handler = new();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Insight.Shared.Results.Models.Result<string>.Fail("failed", "ERROR"));
        services.AddSingleton(handler.Object);
        services.AddTransient<IQueryBus, QueryBus>();

        ServiceProvider provider = services.BuildServiceProvider();
        IQueryBus bus = provider.GetRequiredService<IQueryBus>();
        Func<Task> action = async () => await bus.SendAsync<TestQuery, string>(new TestQuery(), CancellationToken.None);

        await action.Should().ThrowAsync<Insight.Application.Core.Exceptions.ApplicationException>();
    }

    /// <summary>
    /// 测试查询结果为空时返回默认值。
    /// </summary>
    [Test]
    public async Task Should_ReturnDefault_When_QueryResultIsNull()
    {
        ServiceCollection services = new();
        Mock<IQueryHandler<TestQuery, string>> handler = new();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IResult<string>)null!);
        services.AddSingleton(handler.Object);
        services.AddTransient<IQueryBus, QueryBus>();

        ServiceProvider provider = services.BuildServiceProvider();
        IQueryBus bus = provider.GetRequiredService<IQueryBus>();
        string? result = await bus.SendAsync<TestQuery, string>(new TestQuery(), CancellationToken.None);

        result.Should().BeNull();
    }

    /// <summary>
    /// 测试查询为空时抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowException_When_QueryIsNull()
    {
        ServiceCollection services = new();
        services.AddTransient<IQueryBus, QueryBus>();
        ServiceProvider provider = services.BuildServiceProvider();
        IQueryBus bus = provider.GetRequiredService<IQueryBus>();

        Func<Task> action = async () => await bus.SendAsync<TestQuery, string>(null!, CancellationToken.None);
        await action.Should().ThrowAsync<ArgumentNullException>();
    }

    /// <summary>
    /// 测试查询总线会通过管道调度器执行请求。
    /// </summary>
    [Test]
    public async Task Should_UsePipelineDispatcher_When_DispatcherProvided()
    {
        ServiceCollection services = new();
        Mock<IQueryHandler<TestQuery, string>> handler = new();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Insight.Shared.Results.Models.Result<string>.Success("value"));
        services.AddSingleton(handler.Object);

        ServiceProvider provider = services.BuildServiceProvider();
        Mock<IPipelineDispatcher> dispatcher = new();
        dispatcher
            .Setup(x => x.DispatchAsync<TestQuery, IResult<string>>(
                It.IsAny<TestQuery>(),
                It.IsAny<Func<CancellationToken, Task<IResult<string>>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Insight.Shared.Results.Models.Result<string>.Success("value"));
        QueryBus bus = new(provider, dispatcher.Object);

        string? result = await bus.SendAsync<TestQuery, string>(new TestQuery(), CancellationToken.None);

        result.Should().Be("value");
        dispatcher.Verify(x => x.DispatchAsync<TestQuery, IResult<string>>(
            It.IsAny<TestQuery>(),
            It.IsAny<Func<CancellationToken, Task<IResult<string>>>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// 测试服务提供器为空时抛出异常。
    /// </summary>
    [Test]
    public void Should_ThrowException_When_ServiceProviderIsNull()
    {
        Action action = () => _ = new QueryBus(null!);
        action.Should().Throw<ArgumentNullException>();
    }

    /// <summary>
    /// 测试查询总线会为总线和模块上报运行时健康进度。
    /// </summary>
    [Test]
    public async Task Should_ReportRuntimeHealthForBusAndModule_When_ModuleQueryHandled()
    {
        ServiceCollection services = new();
        Mock<IQueryHandler<OrdersModuleQuery, string>> handler = new();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<OrdersModuleQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Insight.Shared.Results.Models.Result<string>.Success("value"));
        services.AddSingleton(handler.Object);

        ServiceProvider provider = services.BuildServiceProvider();
        FrozenTimeProvider timeProvider = new();
        timeProvider.Freeze(new DateTime(2026, 3, 17, 4, 0, 0, DateTimeKind.Utc));
        InMemoryRuntimeComponentHealthRegistry runtimeRegistry = new();
        IRuntimeComponentHealthRegistry registry = runtimeRegistry;
        QueryBus bus = new(provider, null, registry, timeProvider);

        string? result = await bus.SendAsync<OrdersModuleQuery, string>(new OrdersModuleQuery(), CancellationToken.None);

        result.Should().Be("value");
        runtimeRegistry.GetSnapshots().Should().Contain(item =>
            item.ComponentName == "QueryBus"
            && item.ComponentType == RuntimeComponentType.BusPipeline
            && item.State == RuntimeComponentState.Healthy);
        runtimeRegistry.GetSnapshots().Should().Contain(item =>
            item.ComponentName == "Module:Orders"
            && item.ComponentType == RuntimeComponentType.Module
            && item.State == RuntimeComponentState.Healthy);
    }
}
