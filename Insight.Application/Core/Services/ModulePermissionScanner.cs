using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using System.Reflection;

namespace Insight.Application.Core.Services;

/// <summary>
/// 模块权限扫描器实现。
/// </summary>
public sealed class ModulePermissionScanner : IModulePermissionScanner
{
    /// <summary>
    /// 扫描程序集并收集模块权限定义。
    /// </summary>
    /// <param name="assemblies">要扫描的程序集集合。</param>
    /// <returns>模块权限定义集合。</returns>
    public IReadOnlyCollection<PermissionDefinition> Scan(IEnumerable<Assembly> assemblies)
    {
        if (assemblies == null)
        {
            return Array.Empty<PermissionDefinition>();
        }

        var providers = assemblies
            .Where(assembly => assembly != null)
            .SelectMany(assembly => assembly.DefinedTypes)
            .Where(type => type is { IsClass: true, IsAbstract: false } && typeof(IModulePermissionProvider).IsAssignableFrom(type.AsType()))
            .Select(type =>
            {
                try
                {
                    return Activator.CreateInstance(type.AsType());
                }
                catch
                {
                    return null;
                }
            })
            .OfType<IModulePermissionProvider>()
            .ToArray();

        if (providers.Length == 0)
        {
            return Array.Empty<PermissionDefinition>();
        }

        var definitions = providers
            .SelectMany(provider => provider.GetPermissions())
            .Where(definition => definition != null)
            .GroupBy(definition => definition.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(definition => definition.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return definitions;
    }
}



