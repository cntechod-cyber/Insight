using Insight.Application.Interfaces;
using Insight.Application.Models;

namespace Insight.Tests.Services;

public sealed class TestPermissionProviderAlpha : IModulePermissionProvider
{
    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return
        [
            new PermissionDefinition("perm.read", "read", "Alpha"),
            new PermissionDefinition("perm.zeta", "zeta", "Alpha")
        ];
    }
}
