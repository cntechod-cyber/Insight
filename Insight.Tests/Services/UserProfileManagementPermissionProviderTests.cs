using FluentAssertions;
using Insight.Application.Modules.UserProfileManagement.Permissions;
using NUnit.Framework;

namespace Insight.Tests.Services;

[TestFixture]
public class UserProfileManagementPermissionProviderTests
{
    [Test]
    public void Should_ReturnPermissionDefinitions()
    {
        var provider = new UserProfileManagementPermissionProvider();

        var permissions = provider.GetPermissions();

        permissions.Should().HaveCount(4);
        permissions.Should().Contain(item => item.Name == "userprofiles.read" && item.Module == "UserProfileManagement");
        permissions.Should().Contain(item => item.Name == "userprofiles.read_sensitive" && item.Module == "UserProfileManagement");
        permissions.Should().Contain(item => item.Name == "userprofiles.write" && item.Module == "UserProfileManagement");
        permissions.Should().Contain(item => item.Name == "userprofiles.fields.manage" && item.Module == "UserProfileManagement");
    }
}
