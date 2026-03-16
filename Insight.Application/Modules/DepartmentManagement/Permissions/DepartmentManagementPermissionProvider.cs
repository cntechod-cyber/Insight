using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;

namespace Insight.Application.Modules.DepartmentManagement.Permissions;

/// <summary>
/// 部门管理模块权限提供器。
/// </summary>
public sealed class DepartmentManagementPermissionProvider : IModulePermissionProvider
{
    /// <summary>
    /// 获取部门管理模块权限定义列表。
    /// </summary>
    /// <returns>权限定义集合。</returns>
    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return
        [
            new PermissionDefinition("departments.read", "读取部门数据", "DepartmentManagement"),
            new PermissionDefinition("departments.write", "维护部门数据", "DepartmentManagement")
        ];
    }
}


