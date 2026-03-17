using FluentAssertions;
using Insight.Application.Modules.PermissionManagement.Interfaces;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Web.Core.Observability;
using Insight.Web.Services.Authentication;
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
    public async Task Should_ReturnNoResult_When_ApiKeyNotConfigured()
    {
        HeaderAuthenticationHandler handler = CreateHandler(new HeaderAuthenticationOptions
        {
            ApiKey = string.Empty
        }, new DefaultHttpContext());

        AuthenticateResult result = await handler.AuthenticateAsync();

        result.Succeeded.Should().BeFalse();
        result.None.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnNoResult_When_ApiKeyHeaderMismatch()
    {
        DefaultHttpContext context = new();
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
        DefaultHttpContext context = new();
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
        DefaultHttpContext context = new();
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
    public async Task Should_Fail_When_UserDoesNotExist()
    {
        DefaultHttpContext context = new();
        context.Request.Headers["X-Auth-Key"] = "expected-key";
        context.Request.Headers["X-User-Id"] = "missing-user";
        HeaderAuthenticationHandler handler = CreateHandler(new HeaderAuthenticationOptions
        {
            ApiKey = "expected-key"
        }, context);

        AuthenticateResult result = await handler.AuthenticateAsync();

        result.Succeeded.Should().BeFalse();
        result.Failure.Should().NotBeNull();
        result.Failure!.Message.Should().Contain("user is invalid");
    }

    [Test]
    public async Task Should_SucceedAndBuildClaims_When_UserHeaderValid()
    {
        DefaultHttpContext context = new();
        context.Request.Headers["X-Auth-Key"] = "expected-key";
        context.Request.Headers["X-User-Id"] = "user-001";
        context.Request.Headers["X-User-Roles"] = "admin,root";
        context.Request.Headers["X-Permission-Version"] = "pv-forged";
        HeaderAuthenticationHandler handler = CreateHandler(
            new HeaderAuthenticationOptions
            {
                ApiKey = "expected-key"
            },
            context,
            seedUser: true,
            sessionVersion: "pv-1");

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

    private static HeaderAuthenticationHandler CreateHandler(HeaderAuthenticationOptions options, HttpContext context, bool seedUser = false, string sessionVersion = "pv-1")
    {
        Mock<IOptionsMonitor<HeaderAuthenticationOptions>> monitor = new();
        monitor.Setup(x => x.CurrentValue).Returns(options);
        monitor.Setup(x => x.Get(It.IsAny<string>())).Returns(options);
        SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();
        DbContextOptions<AppDbContext> dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        AppDbContext dbContext = new(dbOptions);
        dbContext.Database.EnsureCreated();
        if (seedUser)
        {
            dbContext.UserAccounts.Add(new UserAccount
            {
                UserId = "user-001",
                DisplayName = "测试用户",
                Email = "user001@test.local",
                Roles = "admin,ops",
                Status = UserStatus.Active,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
            dbContext.SaveChanges();
        }

        Mock<IUserPermissionSessionVersionStore> sessionVersionStore = new();
        sessionVersionStore.Setup(x => x.GetOrCreateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessionVersion);
        HeaderAuthenticationHandler handler = new(
            monitor.Object,
            NullLoggerFactory.Instance,
            UrlEncoder.Default,
            dbContext,
            sessionVersionStore.Object);
        AuthenticationScheme scheme = new(
            HeaderAuthenticationOptions.SchemeName,
            null,
            typeof(HeaderAuthenticationHandler));
        handler.InitializeAsync(scheme, context).GetAwaiter().GetResult();
        return handler;
    }
}
