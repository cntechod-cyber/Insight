using Insight.Application.Interfaces;
using Insight.Application.Models;

namespace Insight.Tests.Services;

public sealed class TestPermissionProviderThrowingCtor : IModulePermissionProvider
{
    public TestPermissionProviderThrowingCtor()
    {
        throw new InvalidOperationException("ctor failed");
    }

    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return
        [
            new PermissionDefinition("perm.fail", "fail", "Throw")
        ];
    }
}
