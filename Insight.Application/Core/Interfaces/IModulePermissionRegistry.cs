using Insight.Application.Modules.FeatureFlags.Models;

namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 模块权限注册表接口。
/// </summary>
public interface IModulePermissionRegistry
{
    /// <summary>
    /// 获取全部已注册的模块权限定义。
    /// </summary>
    /// <returns>模块权限定义集合。</returns>
    IReadOnlyCollection<PermissionDefinition> GetAll();
}



