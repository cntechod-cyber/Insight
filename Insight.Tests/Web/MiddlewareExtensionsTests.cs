// @file middleware-extensions-tests.cs
// @description 中间件扩展方法单元测试。

using FluentAssertions;
using Insight.Web.Core.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Insight.Tests.Web;

/// <summary>
/// 中间件扩展方法测试。
/// </summary>
[TestFixture]
public class MiddlewareExtensionsTests
{
    /// <summary>
    /// 测试扩展方法返回同一构建器实例。
    /// </summary>
    [Test]
    public void Should_ReturnSameBuilder_When_UseGlobalExceptionMiddlewareCalled()
    {
        var services = new ServiceCollection();
        var provider = services.BuildServiceProvider();
        var builder = new ApplicationBuilder(provider);

        var result = builder.UseGlobalExceptionMiddleware();

        result.Should().BeSameAs(builder);
    }

    /// <summary>
    /// 测试 API 版本治理中间件扩展方法返回同一构建器实例。
    /// </summary>
    [Test]
    public void Should_ReturnSameBuilder_When_UseApiVersioningMiddlewareCalled()
    {
        var services = new ServiceCollection();
        var provider = services.BuildServiceProvider();
        var builder = new ApplicationBuilder(provider);

        var result = builder.UseApiVersioningMiddleware();

        result.Should().BeSameAs(builder);
    }
}


