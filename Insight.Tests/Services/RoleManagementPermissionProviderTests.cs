using FluentAssertions;
using Insight.Application.Modules.RoleManagement.Permissions;
using NUnit.Framework;

namespace Insight.Tests.Services;

[TestFixture]
public class RoleManagementPermissionProviderTests
{
    [Test]
    public void Should_ReturnPermissionDefinitions()
    {
        var provider = new RoleManagementPermissionProvider();

        var permissions = provider.GetPermissions();

        permissions.Should().HaveCount(7);
        permissions.Should().Contain(item => item.Name == "roles.read" && item.Module == "RoleManagement");
        permissions.Should().Contain(item => item.Name == "roles.create" && item.Module == "RoleManagement");
        permissions.Should().Contain(item => item.Name == "roles.update" && item.Module == "RoleManagement");
        permissions.Should().Contain(item => item.Name == "roles.enable" && item.Module == "RoleManagement");
        permissions.Should().Contain(item => item.Name == "roles.disable" && item.Module == "RoleManagement");
        permissions.Should().Contain(item => item.Name == "roles.delete" && item.Module == "RoleManagement");
        permissions.Should().Contain(item => item.Name == "roles.copy" && item.Module == "RoleManagement");
    }
}
