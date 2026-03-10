using FluentAssertions;
using Insight.Application.Modules.UserManagement.Permissions;
using NUnit.Framework;

namespace Insight.Tests.Services;

[TestFixture]
public class UserManagementPermissionProviderTests
{
    [Test]
    public void Should_ReturnPermissionDefinitions()
    {
        var provider = new UserManagementPermissionProvider();

        var permissions = provider.GetPermissions();

        permissions.Should().HaveCount(6);
        permissions.Should().Contain(item => item.Name == "users.read" && item.Module == "UserManagement");
        permissions.Should().Contain(item => item.Name == "users.create" && item.Module == "UserManagement");
        permissions.Should().Contain(item => item.Name == "users.update" && item.Module == "UserManagement");
        permissions.Should().Contain(item => item.Name == "users.roles.unassign" && item.Module == "UserManagement");
        permissions.Should().Contain(item => item.Name == "users.disable" && item.Module == "UserManagement");
        permissions.Should().Contain(item => item.Name == "users.delete" && item.Module == "UserManagement");
    }
}
