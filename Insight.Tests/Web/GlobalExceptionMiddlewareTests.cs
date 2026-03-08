// @file global-exception-middleware-tests.cs
// @description 全局异常处理中间件单元测试。

using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using FluentAssertions;
using Insight.Shared.Results.Models;
using Moq;
using NUnit.Framework;
using Insight.Web.Middleware;
using ApplicationException = Insight.Application.Exceptions.ApplicationException;
using ValidationException = Insight.Application.Exceptions.ValidationException;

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
        var response = JsonSerializer.Deserialize<ApiResponse>(json);

        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Code.Should().Be("INTERNAL_ERROR");
        response.Message.Should().Be("服务器内部错误，请联系管理员。");
        response.Timestamp.Should().NotBe(default);
        response.Error.Should().NotBeNull();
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

    [Test]
    public async Task Should_Return400_When_ValidationExceptionThrown()
    {
        RequestDelegate next = _ => throw new ValidationException("bad request", new[] { "f1", "f2" });
        var logger = new Mock<ILogger<GlobalExceptionMiddleware>>();
        var middleware = new GlobalExceptionMiddleware(next, logger.Object);
        var context = new DefaultHttpContext();
        var stream = new MemoryStream();
        context.Response.Body = stream;

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(400);
        var response = await DeserializeResponseAsync(stream);
        response.Success.Should().BeFalse();
        response.Code.Should().Be("VALIDATION_FAILED");
        response.Message.Should().Be("bad request");
        response.Errors.Should().BeEquivalentTo(new[] { "f1", "f2" });
        response.Error.Should().NotBeNull();
        response.Error!.Details.Should().BeEquivalentTo(new[] { "f1", "f2" });
    }

    [Test]
    public async Task Should_MaskSensitiveValues_When_ValidationExceptionContainsSecrets()
    {
        RequestDelegate next = _ => throw new ValidationException("AdminKey=admin-secret", new[] { "recoveryToken: token-001" });
        var logger = new Mock<ILogger<GlobalExceptionMiddleware>>();
        var middleware = new GlobalExceptionMiddleware(next, logger.Object);
        var context = new DefaultHttpContext();
        var stream = new MemoryStream();
        context.Response.Body = stream;

        await middleware.InvokeAsync(context);

        var response = await DeserializeResponseAsync(stream);
        response.Message.Should().Be("AdminKey=******");
        response.Errors.Should().BeEquivalentTo(new[] { "recoveryToken: ******" });
    }

    [TestCase("UNAUTHORIZED", 401)]
    [TestCase("FORBIDDEN", 403)]
    [TestCase("TOO_MANY_REQUESTS", 429)]
    [TestCase("ANY_OTHER", 400)]
    public async Task Should_MapApplicationExceptionStatusCodes(string errorCode, int statusCode)
    {
        RequestDelegate next = _ => throw new ApplicationException("m", errorCode);
        var logger = new Mock<ILogger<GlobalExceptionMiddleware>>();
        var middleware = new GlobalExceptionMiddleware(next, logger.Object);
        var context = new DefaultHttpContext();
        var stream = new MemoryStream();
        context.Response.Body = stream;

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(statusCode);
        var response = await DeserializeResponseAsync(stream);
        response.Success.Should().BeFalse();
        response.Code.Should().Be(errorCode);
        response.Message.Should().Be("m");
    }

    private static async Task<ApiResponse> DeserializeResponseAsync(MemoryStream stream)
    {
        stream.Position = 0;
        var json = await new StreamReader(stream, Encoding.UTF8).ReadToEndAsync();
        var response = JsonSerializer.Deserialize<ApiResponse>(json);
        response.Should().NotBeNull();
        return response!;
    }
}
