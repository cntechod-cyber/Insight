using FluentAssertions;
using Insight.Web.Controllers.Api;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;

namespace Insight.Tests.Controllers;

[TestFixture]
public class ApiVersionRouteTests
{
    [Test]
    public void Should_DefineVersionedAndLegacyRoutes_When_LicenseControllerConfigured()
    {
        var routes = typeof(LicenseController).GetCustomAttributes(typeof(RouteAttribute), inherit: true)
            .Cast<RouteAttribute>()
            .Select(x => x.Template)
            .ToArray();
        var apiExplorer = typeof(LicenseController).GetCustomAttributes(typeof(ApiExplorerSettingsAttribute), inherit: true)
            .Cast<ApiExplorerSettingsAttribute>()
            .Single();

        routes.Should().Contain("api/v1/licenses");
        routes.Should().Contain("api/licenses");
        apiExplorer.GroupName.Should().Be("v1");
    }

    [Test]
    public void Should_DefineVersionedAndLegacyRoutes_When_SystemControllerConfigured()
    {
        var routes = typeof(SystemController).GetCustomAttributes(typeof(RouteAttribute), inherit: true)
            .Cast<RouteAttribute>()
            .Select(x => x.Template)
            .ToArray();
        var apiExplorer = typeof(SystemController).GetCustomAttributes(typeof(ApiExplorerSettingsAttribute), inherit: true)
            .Cast<ApiExplorerSettingsAttribute>()
            .Single();

        routes.Should().Contain("api/v1/system");
        routes.Should().Contain("api/system");
        apiExplorer.GroupName.Should().Be("v1");
    }

    [Test]
    public void Should_DefineVersionedAndLegacyRoutes_When_FeatureFlagControllerConfigured()
    {
        var routes = typeof(FeatureFlagController).GetCustomAttributes(typeof(RouteAttribute), inherit: true)
            .Cast<RouteAttribute>()
            .Select(x => x.Template)
            .ToArray();
        var apiExplorer = typeof(FeatureFlagController).GetCustomAttributes(typeof(ApiExplorerSettingsAttribute), inherit: true)
            .Cast<ApiExplorerSettingsAttribute>()
            .Single();

        routes.Should().Contain("api/v1/feature-flags");
        routes.Should().Contain("api/feature-flags");
        apiExplorer.GroupName.Should().Be("v1");
    }
}
