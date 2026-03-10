using FluentAssertions;
using Insight.Web.Services.Context;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;
using System.Security.Claims;

namespace Insight.Tests.Web;

[TestFixture]
public class HttpRequestContextAccessorTests
{
    [Test]
    public void Should_ReadUserIdFromClaimsBeforeHeader()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-User-Id"] = "header-user";
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("sub", "claim-user")
        }, "header-auth"));
        var accessor = new HttpRequestContextAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.UserId.Should().Be("claim-user");
        accessor.IsAuthenticated.Should().BeTrue();
    }

    [Test]
    public void Should_FallbackUserIdToHeader_When_ClaimMissing()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-User-Id"] = "header-user";
        var accessor = new HttpRequestContextAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.UserId.Should().Be("header-user");
        accessor.IsAuthenticated.Should().BeFalse();
    }

    [Test]
    public void Should_ReadRolesFromClaims_When_RoleClaimsExist()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-User-Roles"] = "guest";
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("role", "Admin"),
            new Claim("role", "admin"),
            new Claim("role", "Operator")
        }));
        var accessor = new HttpRequestContextAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.Roles.Should().BeEquivalentTo(new[] { "Admin", "Operator" });
    }

    [Test]
    public void Should_FallbackRolesToHeader_When_ClaimRolesMissing()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-User-Roles"] = " admin, user ,ADMIN ";
        var accessor = new HttpRequestContextAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.Roles.Should().BeEquivalentTo(new[] { "admin", "user" });
    }

    [Test]
    public void Should_ReturnTraceIdAndHandleNullContext()
    {
        var context = new DefaultHttpContext { TraceIdentifier = "trace-1" };
        var accessor = new HttpRequestContextAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.TraceId.Should().Be("trace-1");

        var emptyContextAccessor = new HttpContextAccessor { HttpContext = null };
        var nullAccessor = new HttpRequestContextAccessor(emptyContextAccessor);

        nullAccessor.TraceId.Should().BeEmpty();
        nullAccessor.UserId.Should().BeNull();
        nullAccessor.Roles.Should().BeEmpty();
        nullAccessor.SessionPermissionVersion.Should().BeNull();
        nullAccessor.IsAuthenticated.Should().BeFalse();
    }

    [Test]
    public void Should_ReadUserIdFromUserIdClaim_When_SubMissing()
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("user_id", "u-2")
        }));
        var accessor = new HttpRequestContextAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.UserId.Should().Be("u-2");
    }

    [Test]
    public void Should_ReturnNullUserId_When_ClaimAndHeaderMissing()
    {
        var context = new DefaultHttpContext();
        var accessor = new HttpRequestContextAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.UserId.Should().BeNull();
    }

    [Test]
    public void Should_ReturnEmptyRoles_When_HeaderMissing()
    {
        var context = new DefaultHttpContext();
        var accessor = new HttpRequestContextAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.Roles.Should().BeEmpty();
    }

    [Test]
    public void Should_ReadSessionPermissionVersionFromClaimBeforeHeader()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Permission-Version"] = "header-version";
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("permission_version", "claim-version")
        }, "header-auth"));
        var accessor = new HttpRequestContextAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.SessionPermissionVersion.Should().Be("claim-version");
    }

    [Test]
    public void Should_FallbackSessionPermissionVersionToHeader_When_ClaimMissing()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Permission-Version"] = "header-version";
        var accessor = new HttpRequestContextAccessor(new HttpContextAccessor { HttpContext = context });

        accessor.SessionPermissionVersion.Should().Be("header-version");
    }

    [Test]
    public void Should_ThrowException_When_HttpContextAccessorIsNull()
    {
        var action = () => new HttpRequestContextAccessor(null!);

        action.Should().Throw<ArgumentNullException>();
    }
}
