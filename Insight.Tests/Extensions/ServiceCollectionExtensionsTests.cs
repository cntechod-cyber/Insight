// @file service-collection-extensions-tests.cs
// @description 应用服务注册扩展测试。

using Microsoft.Extensions.DependencyInjection;
using FluentAssertions;
using NUnit.Framework;
using Insight.Application.Extensions;
using Insight.Application.Interfaces;
using Insight.Shared.Events.Interfaces;

namespace Insight.Tests.Extensions;

/// <summary>
/// 应用服务注册扩展测试。
/// </summary>
[TestFixture]
public class ServiceCollectionExtensionsTests
{
    /// <summary>
    /// 测试应用服务注册能够解析总线与处理器。
    /// </summary>
    [Test]
    public void Should_RegisterBusesAndHandlers_When_AddApplicationServicesCalled()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplicationServices(typeof(TestRegisterCommandHandler).Assembly);

        var provider = services.BuildServiceProvider();

        provider.GetService<ICommandBus>().Should().NotBeNull();
        provider.GetService<IQueryBus>().Should().NotBeNull();
        provider.GetService<IEventPublisher>().Should().NotBeNull();
        provider.GetService<ICommandHandler<TestRegisterCommand, string>>().Should().NotBeNull();
        provider.GetService<ICommandHandler<TestRegisterVoidCommand>>().Should().NotBeNull();
        provider.GetService<IQueryHandler<TestRegisterQuery, string>>().Should().NotBeNull();
        provider.GetService<IEventHandler<TestRegisterEvent>>().Should().NotBeNull();
    }
}
