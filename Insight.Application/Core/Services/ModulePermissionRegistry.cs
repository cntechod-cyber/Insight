using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using System.Reflection;

namespace Insight.Application.Core.Services;

/// <summary>
/// 模块权限注册表实现。
/// </summary>
public sealed class ModulePermissionRegistry : IModulePermissionRegistry
{
    /// <summary>
    /// 模块权限扫描器。
    /// </summary>
    private readonly IModulePermissionScanner _scanner;

    /// <summary>
    /// 初始化模块权限注册表实例。
    /// </summary>
    /// <param name="scanner">模块权限扫描器。</param>
    public ModulePermissionRegistry(IModulePermissionScanner scanner)
    {
        _scanner = scanner ?? throw new ArgumentNullException(nameof(scanner));
    }

    /// <summary>
    /// 获取全部已注册的模块权限定义。
    /// </summary>
    /// <returns>模块权限定义集合。</returns>
    public IReadOnlyCollection<PermissionDefinition> GetAll()
    {
        Assembly[] assemblies = AppDomain.CurrentDomain
            .GetAssemblies()
            .Where(assembly => !assembly.IsDynamic)
            .ToArray();
        return _scanner.Scan(assemblies);
    }
}



