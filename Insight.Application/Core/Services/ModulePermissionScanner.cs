using System.Reflection;
using Microsoft.Extensions.Logging;
using Insight.Application.Core.Interfaces;

namespace Insight.Application.Core.Services;

/// <summary>
/// 模块权限扫描器实现。
/// </summary>
public sealed class ModulePermissionScanner : IModulePermissionScanner
{
    /// <summary>
    /// 日志记录器，用于记录模块权限提供器反射实例化失败信息。
    /// </summary>
    private readonly ILogger<ModulePermissionScanner>? _logger;

    /// <summary>
    /// 初始化模块权限扫描器实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    public ModulePermissionScanner(ILogger<ModulePermissionScanner>? logger = null)
    {
        _logger = logger;
    }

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
                catch (Exception ex) when (ex is MissingMethodException or MemberAccessException or TargetInvocationException or TypeLoadException)
                {
                    _logger?.LogWarning(ex, "ModulePermissionScanner failed to create permission provider {ProviderType}.", type.FullName);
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
