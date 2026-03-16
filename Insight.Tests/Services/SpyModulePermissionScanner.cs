using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using System.Reflection;

namespace Insight.Tests.Services;

public sealed class SpyModulePermissionScanner : IModulePermissionScanner
{
    public IReadOnlyCollection<PermissionDefinition> Result { get; set; } = Array.Empty<PermissionDefinition>();

    public IReadOnlyCollection<Assembly>? LastAssemblies { get; private set; }

    public IReadOnlyCollection<PermissionDefinition> Scan(IEnumerable<Assembly> assemblies)
    {
        LastAssemblies = assemblies?.ToArray();
        return Result;
    }
}


