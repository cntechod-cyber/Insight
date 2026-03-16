using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;

namespace Insight.Application.Modules.AuditManagement.Permissions;

/// <summary>
/// 审计管理模块权限提供器。
/// </summary>
public sealed class AuditManagementPermissionProvider : IModulePermissionProvider
{
    /// <summary>
    /// 获取审计管理模块权限定义列表。
    /// </summary>
    /// <returns>权限定义集合。</returns>
    public IReadOnlyCollection<PermissionDefinition> GetPermissions()
    {
        return
        [
            new PermissionDefinition("audits.read", "读取审计日志", "AuditManagement")
        ];
    }
}


