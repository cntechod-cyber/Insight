using FluentAssertions;
using Insight.Application.Modules.PermissionManagement.Permissions;
using NUnit.Framework;

namespace Insight.Tests.Services;

[TestFixture]
public class PermissionManagementPermissionProviderTests
{
    [Test]
    public void Should_ReturnPermissionDefinitions()
    {
        var provider = new PermissionManagementPermissionProvider();

        var permissions = provider.GetPermissions();

        permissions.Should().HaveCount(4);
        permissions.Should().Contain(
            item => item.Name == "permissions.read" && item.Module == "PermissionManagement");
        permissions.Should().Contain(
            item => item.Name == "permissions.grant" && item.Module == "PermissionManagement");
        permissions.Should().Contain(
            item => item.Name == "permissions.revoke" && item.Module == "PermissionManagement");
        permissions.Should().Contain(
            item => item.Name == "permissions.refresh" && item.Module == "PermissionManagement");
    }
}
