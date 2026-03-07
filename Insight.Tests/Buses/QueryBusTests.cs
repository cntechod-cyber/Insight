// @file query-bus-tests.cs
// @description 查询总线单元测试。

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Insight.Application.Interfaces;
using Insight.Application.Services;
using Insight.Shared.Results.Interfaces;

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
        var services = new ServiceCollection();
        var handler = new Mock<IQueryHandler<TestQuery, string>>();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Insight.Shared.Results.Models.Result<string>.Success("value"));
        services.AddSingleton(handler.Object);
        services.AddTransient<IQueryBus, QueryBus>();

        var provider = services.BuildServiceProvider();
        var bus = provider.GetRequiredService<IQueryBus>();
        var result = await bus.SendAsync<TestQuery, string>(new TestQuery(), CancellationToken.None);

        result.Should().Be("value");
    }

    /// <summary>
    /// 测试查询结果失败时抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowException_When_QueryResultFailed()
    {
        var services = new ServiceCollection();
        var handler = new Mock<IQueryHandler<TestQuery, string>>();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Insight.Shared.Results.Models.Result<string>.Fail("failed", "ERROR"));
        services.AddSingleton(handler.Object);
        services.AddTransient<IQueryBus, QueryBus>();

        var provider = services.BuildServiceProvider();
        var bus = provider.GetRequiredService<IQueryBus>();
        var action = async () => await bus.SendAsync<TestQuery, string>(new TestQuery(), CancellationToken.None);

        await action.Should().ThrowAsync<Insight.Application.Exceptions.ApplicationException>();
    }

    /// <summary>
    /// 测试查询结果为空时返回默认值。
    /// </summary>
    [Test]
    public async Task Should_ReturnDefault_When_QueryResultIsNull()
    {
        var services = new ServiceCollection();
        var handler = new Mock<IQueryHandler<TestQuery, string>>();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Insight.Shared.Results.Interfaces.IResult<string>)null!);
        services.AddSingleton(handler.Object);
        services.AddTransient<IQueryBus, QueryBus>();

        var provider = services.BuildServiceProvider();
        var bus = provider.GetRequiredService<IQueryBus>();
        var result = await bus.SendAsync<TestQuery, string>(new TestQuery(), CancellationToken.None);

        result.Should().BeNull();
    }

    /// <summary>
    /// 测试查询为空时抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowException_When_QueryIsNull()
    {
        var services = new ServiceCollection();
        services.AddTransient<IQueryBus, QueryBus>();
        var provider = services.BuildServiceProvider();
        var bus = provider.GetRequiredService<IQueryBus>();

        var action = async () => await bus.SendAsync<TestQuery, string>(null!, CancellationToken.None);
        await action.Should().ThrowAsync<ArgumentNullException>();
    }

    [Test]
    public async Task Should_UsePipelineDispatcher_When_DispatcherProvided()
    {
        var services = new ServiceCollection();
        var handler = new Mock<IQueryHandler<TestQuery, string>>();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Insight.Shared.Results.Models.Result<string>.Success("value"));
        services.AddSingleton(handler.Object);

        var provider = services.BuildServiceProvider();
        var dispatcher = new Mock<IPipelineDispatcher>();
        dispatcher
            .Setup(x => x.DispatchAsync<TestQuery, IResult<string>>(
                It.IsAny<TestQuery>(),
                It.IsAny<Func<CancellationToken, Task<IResult<string>>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Insight.Shared.Results.Models.Result<string>.Success("value"));
        var bus = new QueryBus(provider, dispatcher.Object);

        var result = await bus.SendAsync<TestQuery, string>(new TestQuery(), CancellationToken.None);

        result.Should().Be("value");
        dispatcher.Verify(x => x.DispatchAsync<TestQuery, IResult<string>>(
            It.IsAny<TestQuery>(),
            It.IsAny<Func<CancellationToken, Task<IResult<string>>>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Should_ThrowException_When_ServiceProviderIsNull()
    {
        var action = () => new QueryBus(null!);
        action.Should().Throw<ArgumentNullException>();
    }
}
