using Insight.Application.Interfaces;
using Insight.Application.Models;

namespace Insight.Application.Modules.DepartmentManagement.Permissions;

public sealed class DepartmentManagementPermissionProvider : IModulePermissionProvider
{
    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return
        [
            new PermissionDefinition("departments.read", "读取部门数据", "DepartmentManagement"),
            new PermissionDefinition("departments.write", "维护部门数据", "DepartmentManagement")
        ];
    }
}
