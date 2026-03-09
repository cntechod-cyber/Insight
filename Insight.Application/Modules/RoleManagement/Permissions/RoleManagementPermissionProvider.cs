using Insight.Application.Interfaces;
using Insight.Application.Models;

namespace Insight.Application.Modules.RoleManagement.Permissions;

public sealed class RoleManagementPermissionProvider : IModulePermissionProvider
{
    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return
        [
            new PermissionDefinition("roles.read", "读取角色信息", "RoleManagement"),
            new PermissionDefinition("roles.create", "创建角色", "RoleManagement"),
            new PermissionDefinition("roles.update", "更新角色", "RoleManagement"),
            new PermissionDefinition("roles.disable", "禁用角色", "RoleManagement"),
            new PermissionDefinition("roles.delete", "删除角色", "RoleManagement")
        ];
    }
}
