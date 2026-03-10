using FluentAssertions;
using Insight.Infrastructure.Data;
using Insight.Web.Services.Authentication;
using Insight.Web.Services.Options;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace Insight.Tests.Web;

[TestFixture]
public class HeaderAuthenticationHandlerTests
{
    [Test]
    public async Task Should_Fail_When_ApiKeyNotConfigured()
    {
        HeaderAuthenticationHandler handler = CreateHandler(new HeaderAuthenticationOptions
        {
            ApiKey = string.Empty
        }, new DefaultHttpContext());

        AuthenticateResult result = await handler.AuthenticateAsync();

        result.Succeeded.Should().BeFalse();
        result.Failure.Should().NotBeNull();
        result.Failure!.Message.Should().Contain("not configured");
    }

    [Test]
    public async Task Should_ReturnNoResult_When_ApiKeyHeaderMismatch()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Auth-Key"] = "wrong-key";
        HeaderAuthenticationHandler handler = CreateHandler(new HeaderAuthenticationOptions
        {
            ApiKey = "expected-key"
        }, context);

        AuthenticateResult result = await handler.AuthenticateAsync();

        result.Succeeded.Should().BeFalse();
        result.None.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnNoResult_When_ApiKeyHeaderCaseDifferent()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Auth-Key"] = "EXPECTED-KEY";
        HeaderAuthenticationHandler handler = CreateHandler(new HeaderAuthenticationOptions
        {
            ApiKey = "expected-key"
        }, context);

        AuthenticateResult result = await handler.AuthenticateAsync();

        result.Succeeded.Should().BeFalse();
        result.None.Should().BeTrue();
    }

    [Test]
    public async Task Should_Fail_When_UserIdHeaderMissing()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Auth-Key"] = "expected-key";
        HeaderAuthenticationHandler handler = CreateHandler(new HeaderAuthenticationOptions
        {
            ApiKey = "expected-key"
        }, context);

        AuthenticateResult result = await handler.AuthenticateAsync();

        result.Succeeded.Should().BeFalse();
        result.Failure.Should().NotBeNull();
        result.Failure!.Message.Should().Contain("user id header is missing");
    }

    [Test]
    public async Task Should_SucceedAndBuildClaims_When_HeadersValid()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Auth-Key"] = "expected-key";
        context.Request.Headers["X-User-Id"] = "user-001";
        context.Request.Headers["X-User-Roles"] = "admin, Admin,ops";
        context.Request.Headers["X-Permission-Version"] = "pv-1";
        HeaderAuthenticationHandler handler = CreateHandler(new HeaderAuthenticationOptions
        {
            ApiKey = "expected-key"
        }, context);

        AuthenticateResult result = await handler.AuthenticateAsync();

        result.Succeeded.Should().BeTrue();
        result.Principal.Should().NotBeNull();
        ClaimsPrincipal principal = result.Principal!;
        principal.FindFirstValue("sub").Should().Be("user-001");
        principal.FindFirstValue("user_id").Should().Be("user-001");
        principal.FindFirstValue(ClaimTypes.NameIdentifier).Should().Be("user-001");
        principal.Claims.Where(c => c.Type == "role")
            .Select(c => c.Value)
            .Should()
            .BeEquivalentTo(new[] { "admin", "ops" });
        principal.Claims.Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .Should()
            .BeEquivalentTo(new[] { "admin", "ops" });
        principal.FindFirstValue("permission_version").Should().Be("pv-1");
    }

    private static HeaderAuthenticationHandler CreateHandler(
        HeaderAuthenticationOptions options,
        HttpContext context)
    {
        var monitor = new Mock<IOptionsMonitor<HeaderAuthenticationOptions>>();
        monitor.Setup(x => x.CurrentValue).Returns(options);
        monitor.Setup(x => x.Get(It.IsAny<string>())).Returns(options);
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        var dbContext = new AppDbContext(dbOptions);
        dbContext.Database.EnsureCreated();
        var handler = new HeaderAuthenticationHandler(
            monitor.Object,
            NullLoggerFactory.Instance,
            UrlEncoder.Default,
            dbContext);
        var scheme = new AuthenticationScheme(
            HeaderAuthenticationOptions.SchemeName,
            null,
            typeof(HeaderAuthenticationHandler));
        handler.InitializeAsync(scheme, context).GetAwaiter().GetResult();
        return handler;
    }
}
