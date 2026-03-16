using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;

namespace Insight.Application.Modules.UserManagement.Permissions;

/// <summary>
/// 用户管理模块权限声明实现。
/// </summary>
public sealed class UserManagementPermissionProvider : IModulePermissionProvider
{
    /// <summary>
    /// 获取模块权限定义集合。
    /// </summary>
    /// <returns>权限定义集合。</returns>
    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return
        [
            new PermissionDefinition("users.read", "读取用户信息", "UserManagement"),
            new PermissionDefinition("users.create", "创建用户", "UserManagement"),
            new PermissionDefinition("users.update", "更新用户", "UserManagement"),
            new PermissionDefinition("users.roles.unassign", "解绑用户角色", "UserManagement"),
            new PermissionDefinition("users.disable", "禁用用户", "UserManagement"),
            new PermissionDefinition("users.delete", "删除用户", "UserManagement")
        ];
    }
}


