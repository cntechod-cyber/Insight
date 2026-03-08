namespace Insight.Application.Interfaces;

/// <summary>
/// 模块权限声明提供器接口。
/// </summary>
public interface IModulePermissionProvider
{
    /// <summary>
    /// 获取模块权限定义集合。
    /// </summary>
    /// <returns>权限定义集合。</returns>
    IReadOnlyCollection<Models.PermissionDefinition> GetPermissions();
}
