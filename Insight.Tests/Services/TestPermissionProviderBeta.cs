using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;

namespace Insight.Tests.Services;

public sealed class TestPermissionProviderBeta : IModulePermissionProvider
{
    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return
        [
            new PermissionDefinition("PERM.READ", "read2", "Beta"),
            new PermissionDefinition("perm.alpha", "alpha", "Beta")
        ];
    }
}


