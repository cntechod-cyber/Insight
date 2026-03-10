using FluentAssertions;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Application.Queries;
using NUnit.Framework;

namespace Insight.Tests.Requests;

[TestFixture]
public class QueryRequestTests
{
    [Test]
    public void Should_ExposeFeatureFlagQueryProperties()
    {
        var query = new GetFeatureFlagQuery { FlagName = "Strict" };

        query.FlagName.Should().Be("Strict");
        query.RequireAuthentication.Should().BeTrue();
        query.RequestId.Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    public void Should_ExposeLicenseQueryProperties()
    {
        var query = new GetLicenseQuery { LicenseKey = "LIC-1" };

        query.LicenseKey.Should().Be("LIC-1");
        query.RequireAuthentication.Should().BeTrue();
        query.RequestId.Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    public void Should_ExposeSystemStatusQueryProperties()
    {
        var query = new GetSystemStatusQuery();

        query.RequestId.Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    public void Should_ExposePermissionCatalogQueryProperties()
    {
        var query = new GetPermissionCatalogQuery();

        query.RequireAuthentication.Should().BeTrue();
        query.RequiredRoles.Should().BeEmpty();
        query.RequiredPermissions.Should().ContainSingle(item => item == "permissions.read");
        query.RequestId.Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    public void Should_ExposePermissionTreeQueryProperties()
    {
        var query = new GetPermissionTreeQuery();

        query.RequireAuthentication.Should().BeTrue();
        query.RequiredRoles.Should().BeEmpty();
        query.RequiredPermissions.Should().ContainSingle(item => item == "permissions.read");
        query.RequestId.Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    public void Should_ExposeRolePermissionsQueryProperties()
    {
        var query = new GetRolePermissionsQuery { RoleName = "admin" };

        query.RoleName.Should().Be("admin");
        query.RequireAuthentication.Should().BeTrue();
        query.RequiredRoles.Should().BeEmpty();
        query.RequiredPermissions.Should().ContainSingle(item => item == "permissions.read");
        query.RequestId.Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    public void Should_ExposeUserListQueryProperties()
    {
        var query = new GetUserListQuery { ActiveOnly = true };

        query.ActiveOnly.Should().BeTrue();
        query.RequireAuthentication.Should().BeTrue();
        query.RequiredRoles.Should().BeEmpty();
        query.RequiredPermissions.Should().ContainSingle(item => item == "users.read");
        query.RequestId.Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    public void Should_ExposeUserByIdQueryProperties()
    {
        var query = new GetUserByUserIdQuery { UserId = "u1" };

        query.UserId.Should().Be("u1");
        query.RequireAuthentication.Should().BeTrue();
        query.RequiredRoles.Should().BeEmpty();
        query.RequiredPermissions.Should().ContainSingle(item => item == "users.read");
        query.RequestId.Should().NotBeNullOrWhiteSpace();
    }
}
