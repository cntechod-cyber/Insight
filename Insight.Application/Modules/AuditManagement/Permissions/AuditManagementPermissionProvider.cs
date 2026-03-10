using Insight.Application.Interfaces;
using Insight.Application.Models;

namespace Insight.Application.Modules.AuditManagement.Permissions;

public sealed class AuditManagementPermissionProvider : IModulePermissionProvider
{
    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return
        [
            new PermissionDefinition("audits.read", "读取审计日志", "AuditManagement")
        ];
    }
}
