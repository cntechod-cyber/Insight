using System.Reflection;
using Insight.Application.Interfaces;
using Insight.Application.Models;

namespace Insight.Application.Services;

/// <summary>
/// 模块权限扫描器占位实现。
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
        return Array.Empty<PermissionDefinition>();
    }
}
