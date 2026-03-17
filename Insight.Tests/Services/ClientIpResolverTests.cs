using FluentAssertions;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;

namespace Insight.Tests.Services;

[TestFixture]
public class ClientIpResolverTests
{
    [Test]
    public void Should_ReturnForwardedFor_When_Present()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = "1.2.3.4, 5.6.7.8";
        context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("10.0.0.1");

        string? result = Resolve(context);

        result.Should().Be("10.0.0.1");
    }

    [Test]
    public void Should_ReturnRealIp_When_ForwardedMissing()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Real-IP"] = "9.9.9.9";
        context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("10.0.0.2");

        string? result = Resolve(context);

        result.Should().Be("10.0.0.2");
    }

    [Test]
    public void Should_ReturnConnectionIp_When_HeadersMissing()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("10.0.0.1");

        string? result = Resolve(context);

        result.Should().Be("10.0.0.1");
    }

    [Test]
    public void Should_FallbackToRealIp_When_ForwardedIsEmpty()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = " ";
        context.Request.Headers["X-Real-IP"] = "8.8.8.8";
        context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("10.0.0.3");

        string? result = Resolve(context);

        result.Should().Be("10.0.0.3");
    }

    private static string? Resolve(HttpContext context)
    {
        var type = typeof(Insight.Web.Services.Context.ClientIpResolver);
        var method = type.GetMethod("Resolve", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        return (string?)method!.Invoke(null, new object[] { context });
    }
}
