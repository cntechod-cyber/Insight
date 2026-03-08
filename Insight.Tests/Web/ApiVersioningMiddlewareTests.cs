// @file api-versioning-middleware-tests.cs
// @description API 版本治理中间件单元测试。

using FluentAssertions;
using Insight.Shared.Results.Models;
using Insight.Web.Middleware;
using Insight.Web.Services.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System.Text;
using System.Text.Json;

namespace Insight.Tests.Web;

/// <summary>
/// API 版本治理中间件测试。
/// </summary>
[TestFixture]
public class ApiVersioningMiddlewareTests
{
    /// <summary>
    /// 测试非 API 路径会直接放行。
    /// </summary>
    [Test]
    public async Task Should_PassThrough_When_PathIsNotApi()
    {
        bool called = false;
        RequestDelegate next = _ =>
        {
            called = true;
            return Task.CompletedTask;
        };
        ApiVersioningMiddleware middleware = CreateMiddleware(next);
        DefaultHttpContext context = new();
        context.Request.Path = "/home/index";

        await middleware.InvokeAsync(context);

        called.Should().BeTrue();
    }

    /// <summary>
    /// 测试未指定版本时会使用默认版本并通过。
    /// </summary>
    [Test]
    public async Task Should_UseDefaultVersion_When_VersionNotProvided()
    {
        bool called = false;
        RequestDelegate next = _ =>
        {
            called = true;
            return Task.CompletedTask;
        };
        ApiVersioningMiddleware middleware = CreateMiddleware(next);
        DefaultHttpContext context = new();
        context.Request.Path = "/api/licenses";

        await middleware.InvokeAsync(context);

        called.Should().BeTrue();
        context.Items["api-version"].Should().Be("1.0");
        context.Response.Headers["api-selected-version"].ToString().Should().Be("1.0");
        context.Response.Headers["api-supported-versions"].ToString().Should().Contain("1.0");
    }

    /// <summary>
    /// 测试不支持的版本会返回 400。
    /// </summary>
    [Test]
    public async Task Should_ReturnBadRequest_When_VersionUnsupported()
    {
        RequestDelegate next = _ => Task.CompletedTask;
        ApiVersioningMiddleware middleware = CreateMiddleware(next);
        DefaultHttpContext context = new();
        context.Request.Path = "/api/licenses";
        context.Request.Headers["X-API-Version"] = "2.0";
        MemoryStream stream = new();
        context.Response.Body = stream;

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(400);
        ApiResponse response = await DeserializeResponseAsync(stream);
        response.Success.Should().BeFalse();
        response.Error.Should().NotBeNull();
        response.Error!.Code.Should().Be("API_VERSION_UNSUPPORTED");
    }

    /// <summary>
    /// 测试路由版本与请求版本不一致时返回 400。
    /// </summary>
    [Test]
    public async Task Should_ReturnBadRequest_When_RouteVersionMismatch()
    {
        RequestDelegate next = _ => Task.CompletedTask;
        ApiVersioningMiddleware middleware = CreateMiddleware(next);
        DefaultHttpContext context = new();
        context.Request.Path = "/api/v1/licenses";
        context.Request.QueryString = new QueryString("?api-version=2.0");
        MemoryStream stream = new();
        context.Response.Body = stream;

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(400);
        ApiResponse response = await DeserializeResponseAsync(stream);
        response.Success.Should().BeFalse();
        response.Error.Should().NotBeNull();
        response.Error!.Code.Should().Be("API_VERSION_MISMATCH");
    }

    /// <summary>
    /// 测试弃用版本会附加弃用与下线响应头。
    /// </summary>
    [Test]
    public async Task Should_AddDeprecationHeaders_When_VersionIsDeprecated()
    {
        bool called = false;
        RequestDelegate next = _ =>
        {
            called = true;
            return Task.CompletedTask;
        };
        ApiVersioningOptions options = new()
        {
            HeaderName = "X-API-Version",
            QueryParameterName = "api-version",
            DefaultVersion = "1.0",
            SupportedVersions = new List<string> { "1.0" },
            DeprecatedVersions = new List<string> { "1.0" },
            SunsetUtc = "Wed, 31 Dec 2026 23:59:59 GMT"
        };
        ApiVersioningMiddleware middleware = CreateMiddleware(next, options);
        DefaultHttpContext context = new();
        context.Request.Path = "/api/licenses";
        context.Request.Headers["X-API-Version"] = "1.0";

        await middleware.InvokeAsync(context);

        called.Should().BeTrue();
        context.Response.Headers["Deprecation"].ToString().Should().Be("true");
        context.Response.Headers["Sunset"].ToString().Should().Be("Wed, 31 Dec 2026 23:59:59 GMT");
        context.Response.Headers["api-deprecated-versions"].ToString().Should().Contain("1.0");
    }

    [Test]
    public async Task Should_ReturnBadRequest_When_HeaderAndQueryVersionConflict()
    {
        RequestDelegate next = _ => Task.CompletedTask;
        ApiVersioningMiddleware middleware = CreateMiddleware(next);
        DefaultHttpContext context = new();
        context.Request.Path = "/api/licenses";
        context.Request.QueryString = new QueryString("?api-version=1.0");
        context.Request.Headers["X-API-Version"] = "2.0";
        MemoryStream stream = new();
        context.Response.Body = stream;

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(400);
        ApiResponse response = await DeserializeResponseAsync(stream);
        response.Success.Should().BeFalse();
        response.Error.Should().NotBeNull();
        response.Error!.Code.Should().Be("API_VERSION_CONFLICT");
    }

    /// <summary>
    /// 创建 API 版本治理中间件实例。
    /// </summary>
    /// <param name="next">请求委托。</param>
    /// <param name="options">版本配置项。</param>
    /// <returns>中间件实例。</returns>
    private static ApiVersioningMiddleware CreateMiddleware(RequestDelegate next, ApiVersioningOptions? options = null)
    {
        ApiVersioningOptions resolvedOptions = options ?? new ApiVersioningOptions
        {
            HeaderName = "X-API-Version",
            QueryParameterName = "api-version",
            DefaultVersion = "1.0",
            SupportedVersions = new List<string> { "1.0" },
            DeprecatedVersions = new List<string>()
        };
        Mock<ILogger<ApiVersioningMiddleware>> logger = new();
        return new ApiVersioningMiddleware(next, resolvedOptions, logger.Object);
    }

    /// <summary>
    /// 反序列化响应内容。
    /// </summary>
    /// <param name="stream">响应流。</param>
    /// <returns>统一响应对象。</returns>
    private static async Task<ApiResponse> DeserializeResponseAsync(MemoryStream stream)
    {
        stream.Position = 0;
        string json = await new StreamReader(stream, Encoding.UTF8).ReadToEndAsync();
        JsonSerializerOptions options = new()
        {
            PropertyNameCaseInsensitive = true
        };
        ApiResponse? response = JsonSerializer.Deserialize<ApiResponse>(json, options);
        return response!;
    }
}
