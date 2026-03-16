using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;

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


