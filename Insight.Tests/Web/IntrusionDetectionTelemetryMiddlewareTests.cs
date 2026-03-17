using Insight.Web.Core.Observability;
using Insight.Web.Core.Observability.Interfaces;
using Insight.Web.Core.Observability.Models;
using Microsoft.AspNetCore.Http;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

/// <summary>
/// 入侵检测请求观测中间件测试。
/// </summary>
[TestFixture]
public class IntrusionDetectionTelemetryMiddlewareTests
{
    /// <summary>
    /// 测试中间件会记录请求观测信息。
    /// </summary>
    [Test]
    public async Task Should_RecordObservation_When_RequestCompleted()
    {
        Mock<IRequestObservationStore> requestObservationStore = new();
        DefaultHttpContext context = new();
        context.Request.Path = "/api/system/recover";
        context.Request.Method = "POST";
        context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("127.0.0.1");
        RequestDelegate next = _ =>
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        };
        IntrusionDetectionTelemetryMiddleware middleware = new(next, requestObservationStore.Object);

        await middleware.InvokeAsync(context);

        requestObservationStore.Verify(
            item => item.Record(
                It.Is<RequestObservation>(observation =>
                    observation.ClientIp == "127.0.0.1"
                    && observation.Path == "/api/system/recover"
                    && observation.Method == "POST"
                    && observation.StatusCode == StatusCodes.Status404NotFound)),
            Times.Once);
    }
}
