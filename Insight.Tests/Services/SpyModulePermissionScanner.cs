using System.Reflection;
using Insight.Application.Interfaces;
using Insight.Application.Models;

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
