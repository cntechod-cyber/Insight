// @file global-exception-middleware-tests.cs
// @description 全局异常处理中间件单元测试。

using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Insight.Web.Middleware;
using Insight.Web.Models;

namespace Insight.Tests.Web;

/// <summary>
/// 全局异常处理中间件测试。
/// </summary>
[TestFixture]
public class GlobalExceptionMiddlewareTests
{
    /// <summary>
    /// 测试中间件在异常时返回 JSON 错误响应。
    /// </summary>
    [Test]
    public async Task Should_ReturnJsonError_When_ExceptionThrown()
    {
        RequestDelegate next = _ => throw new InvalidOperationException("boom");
        var logger = new Mock<ILogger<GlobalExceptionMiddleware>>();
        var middleware = new GlobalExceptionMiddleware(next, logger.Object);
        var context = new DefaultHttpContext();
        var stream = new MemoryStream();
        context.Response.Body = stream;

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(500);
        context.Response.ContentType.Should().Be("application/json");

        stream.Position = 0;
        var json = await new StreamReader(stream, Encoding.UTF8).ReadToEndAsync();
        var response = JsonSerializer.Deserialize<ErrorResponse>(json);

        response.Should().NotBeNull();
        response!.Error.Should().Be("An unexpected error occurred.");
        response.Details.Should().Be("boom");
    }

    /// <summary>
    /// 测试中间件在无异常时继续执行。
    /// </summary>
    [Test]
    public async Task Should_PassThrough_When_NoException()
    {
        RequestDelegate next = context =>
        {
            context.Response.StatusCode = 204;
            return Task.CompletedTask;
        };
        var logger = new Mock<ILogger<GlobalExceptionMiddleware>>();
        var middleware = new GlobalExceptionMiddleware(next, logger.Object);
        var context = new DefaultHttpContext();

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(204);
    }
}
