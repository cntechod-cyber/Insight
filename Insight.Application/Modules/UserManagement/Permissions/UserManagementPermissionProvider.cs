using Insight.Application.Interfaces;
using Insight.Application.Models;

namespace Insight.Application.Modules.UserManagement.Permissions;

/// <summary>
/// 用户管理模块权限声明占位实现。
/// </summary>
public sealed class UserManagementPermissionProvider : IModulePermissionProvider
{
    /// <summary>
    /// 获取模块权限定义集合。
    /// </summary>
    /// <returns>权限定义集合。</returns>
    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return Array.Empty<PermissionDefinition>();
    }
}
