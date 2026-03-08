using Insight.Application.Interfaces;
using Insight.Application.Models;

namespace Insight.Application.Services;

/// <summary>
/// 模块权限注册表占位实现。
/// </summary>
public sealed class ModulePermissionRegistry : IModulePermissionRegistry
{
    /// <summary>
    /// 获取全部已注册的模块权限定义。
    /// </summary>
    /// <returns>模块权限定义集合。</returns>
    public IReadOnlyCollection<PermissionDefinition> GetAll()
    {
        return Array.Empty<PermissionDefinition>();
    }
}
