using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.UserProfileManagement.Permissions;

/// <summary>
/// 用户扩展资料模块权限声明实现。
/// </summary>
public sealed class UserProfileManagementPermissionProvider : IModulePermissionProvider
{
    /// <summary>
    /// 获取模块权限定义集合。
    /// </summary>
    /// <returns>权限定义集合。</returns>
    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return
        [
            new PermissionDefinition("userprofiles.read", "读取用户扩展资料", "UserProfileManagement"),
            new PermissionDefinition("userprofiles.read_sensitive", "读取用户敏感扩展资料", "UserProfileManagement"),
            new PermissionDefinition("userprofiles.write", "写入用户扩展资料", "UserProfileManagement"),
            new PermissionDefinition("userprofiles.fields.manage", "管理用户扩展资料字段", "UserProfileManagement")
        ];
    }
}
