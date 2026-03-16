using FluentAssertions;
using Insight.Web.Core.Observability;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class HeaderAuthenticationOptionsTests
{
    [Test]
    public void Should_ExposeExpectedConstantsAndDefaults_When_Created()
    {
        var options = new HeaderAuthenticationOptions();

        HeaderAuthenticationOptions.SchemeName.Should().Be("HeaderApiKey");
        HeaderAuthenticationOptions.SectionName.Should().Be("Authentication");
        options.ApiKeyHeaderName.Should().Be("X-Auth-Key");
        options.UserIdHeaderName.Should().Be("X-User-Id");
        options.UserRolesHeaderName.Should().Be("X-User-Roles");
        options.SessionTokenHeaderName.Should().Be("X-Session-Token");
        options.ApiKey.Should().BeEmpty();
    }
}


