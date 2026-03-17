using FluentAssertions;
using Insight.Web.Services.Context;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;
using System.Net;

namespace Insight.Tests.Web;

[TestFixture]
public class HttpClientIpAccessorTests
{
    [Test]
    public void Should_ReadFirstIpFromXForwardedFor()
    {
        DefaultHttpContext context = new();
        context.Request.Headers["X-Forwarded-For"] = "203.0.113.10, 10.0.0.2";
        context.Connection.RemoteIpAddress = IPAddress.Parse("127.0.0.2");
        var accessor = new HttpClientIpAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.ClientIp.Should().Be("127.0.0.2");
    }

    [Test]
    public void Should_FallbackToXRealIp_When_XForwardedForMissing()
    {
        DefaultHttpContext context = new();
        context.Request.Headers["X-Real-IP"] = "198.51.100.6";
        context.Connection.RemoteIpAddress = IPAddress.Parse("127.0.0.3");
        var accessor = new HttpClientIpAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.ClientIp.Should().Be("127.0.0.3");
    }

    [Test]
    public void Should_FallbackToRemoteIp_When_HeadersMissing()
    {
        DefaultHttpContext context = new();
        context.Connection.RemoteIpAddress = IPAddress.Parse("127.0.0.1");
        var accessor = new HttpClientIpAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.ClientIp.Should().Be("127.0.0.1");
    }

    [Test]
    public void Should_ReturnNull_When_HttpContextMissing()
    {
        var accessor = new HttpClientIpAccessor(new HttpContextAccessor());

        accessor.ClientIp.Should().BeNull();
    }
}
