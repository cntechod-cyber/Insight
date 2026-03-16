using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;

namespace Insight.Application.Modules.PermissionManagement.Permissions;

/// <summary>
/// 权限管理模块权限声明实现。
/// </summary>
public sealed class PermissionManagementPermissionProvider : IModulePermissionProvider
{
    /// <summary>
    /// 获取模块权限定义集合。
    /// </summary>
    /// <returns>权限定义集合。</returns>
    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return
        [
            new PermissionDefinition("permissions.read", "读取权限配置", "PermissionManagement"),
            new PermissionDefinition("permissions.grant", "授予角色权限", "PermissionManagement"),
            new PermissionDefinition("permissions.revoke", "撤销角色权限", "PermissionManagement"),
            new PermissionDefinition("permissions.refresh", "刷新用户权限", "PermissionManagement")
        ];
    }
}


