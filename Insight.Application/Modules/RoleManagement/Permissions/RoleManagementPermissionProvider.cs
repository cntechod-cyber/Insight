using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;

namespace Insight.Application.Modules.RoleManagement.Permissions;

/// <summary>
/// 角色管理权限提供器，定义角色管理模块权限清单。
/// </summary>
public sealed class RoleManagementPermissionProvider : IModulePermissionProvider
{
    /// <summary>
    /// 获取角色管理模块支持的权限定义集合。
    /// </summary>
    /// <returns>权限定义集合。</returns>
    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return
        [
            new PermissionDefinition("roles.read", "读取角色信息", "RoleManagement"),
            new PermissionDefinition("roles.create", "创建角色", "RoleManagement"),
            new PermissionDefinition("roles.update", "更新角色", "RoleManagement"),
            new PermissionDefinition("roles.enable", "启用角色", "RoleManagement"),
            new PermissionDefinition("roles.disable", "禁用角色", "RoleManagement"),
            new PermissionDefinition("roles.delete", "删除角色", "RoleManagement"),
            new PermissionDefinition("roles.copy", "复制角色", "RoleManagement")
        ];
    }
}


