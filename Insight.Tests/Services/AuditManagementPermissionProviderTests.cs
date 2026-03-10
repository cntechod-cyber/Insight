using FluentAssertions;
using Insight.Application.Modules.AuditManagement.Permissions;
using NUnit.Framework;

namespace Insight.Tests.Services;

[TestFixture]
public class AuditManagementPermissionProviderTests
{
    [Test]
    public void Should_ReturnPermissionDefinitions()
    {
        var provider = new AuditManagementPermissionProvider();

        var permissions = provider.GetPermissions();

        permissions.Should().HaveCount(1);
        permissions.Should().Contain(item => item.Name == "audits.read" && item.Module == "AuditManagement");
    }
}
