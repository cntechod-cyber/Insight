using Insight.Application.Modules.FeatureFlags.Models;
using System.Reflection;

namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 模块权限扫描器接口。
/// </summary>
public interface IModulePermissionScanner
{
    /// <summary>
    /// 扫描程序集并收集模块权限定义。
    /// </summary>
    /// <param name="assemblies">要扫描的程序集集合。</param>
    /// <returns>模块权限定义集合。</returns>
    IReadOnlyCollection<PermissionDefinition> Scan(IEnumerable<Assembly> assemblies);
}



