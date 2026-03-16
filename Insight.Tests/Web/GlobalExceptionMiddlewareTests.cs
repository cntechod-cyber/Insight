using FluentAssertions;
using Insight.Application.Core.Exceptions;
using Insight.Shared.Results.Models;
using Insight.Web.Core.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System.Text.Json;

namespace Insight.Tests.Web;

[TestFixture]
public class GlobalExceptionMiddlewareTests
{
    [Test]
    public async Task Should_ReturnValidationFailureResponse_When_ValidationExceptionThrown()
    {
        RequestDelegate next = _ => throw new ValidationException("ApiKey: 123", new[] { "Password=abc" });
        var logger = new Mock<ILogger<GlobalExceptionMiddleware>>();
        var middleware = new GlobalExceptionMiddleware(next, logger.Object);
        var context = CreateHttpContext("trace-valid");

        await middleware.InvokeAsync(context);

        ApiResponse response = await ReadResponseAsync(context.Response);
        context.Response.StatusCode.Should().Be(400);
        response.Success.Should().BeFalse();
        response.Code.Should().Be("VALIDATION_FAILED");
        response.TraceId.Should().Be("trace-valid");
        response.Errors.Should().ContainSingle(item => item.Contains("******"));
    }

    [Test]
    public async Task Should_ReturnApplicationFailureResponse_When_ApplicationExceptionThrown()
    {
        RequestDelegate next = _ => throw new Insight.Application.Core.Exceptions.ApplicationException("not found", "NOT_FOUND");
        var logger = new Mock<ILogger<GlobalExceptionMiddleware>>();
        var middleware = new GlobalExceptionMiddleware(next, logger.Object);
        var context = CreateHttpContext("trace-app");

        await middleware.InvokeAsync(context);

        ApiResponse response = await ReadResponseAsync(context.Response);
        context.Response.StatusCode.Should().Be(404);
        response.Success.Should().BeFalse();
        response.Code.Should().Be("NOT_FOUND");
        response.TraceId.Should().Be("trace-app");
    }

    [Test]
    public async Task Should_ReturnInternalErrorResponse_When_UnexpectedExceptionThrown()
    {
        RequestDelegate next = _ => throw new InvalidOperationException("boom");
        var logger = new Mock<ILogger<GlobalExceptionMiddleware>>();
        var middleware = new GlobalExceptionMiddleware(next, logger.Object);
        var context = CreateHttpContext("trace-err");

        await middleware.InvokeAsync(context);

        ApiResponse response = await ReadResponseAsync(context.Response);
        context.Response.StatusCode.Should().Be(500);
        response.Success.Should().BeFalse();
        response.Code.Should().Be("INTERNAL_ERROR");
        response.TraceId.Should().Be("trace-err");
    }

    private static DefaultHttpContext CreateHttpContext(string traceId)
    {
        var context = new DefaultHttpContext
        {
            TraceIdentifier = traceId
        };
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<ApiResponse> ReadResponseAsync(HttpResponse response)
    {
        response.Body.Position = 0;
        ApiResponse? apiResponse = await JsonSerializer.DeserializeAsync<ApiResponse>(response.Body, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        return apiResponse!;
    }
}


