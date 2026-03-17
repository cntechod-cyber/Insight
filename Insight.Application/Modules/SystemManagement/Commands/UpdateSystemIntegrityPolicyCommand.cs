using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;

namespace Insight.Application.Modules.SystemManagement.Commands;

/// <summary>
/// 更新系统完整性策略命令。
/// </summary>
public sealed class UpdateSystemIntegrityPolicyCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, ISystemProtectionAwareRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 允许变更的配置节列表。
    /// </summary>
    public IReadOnlyCollection<string> AllowedConfigurationChanges { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 允许变更的文件列表。
    /// </summary>
    public IReadOnlyCollection<string> AllowedFileChanges { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 允许变更的关键表列表。
    /// </summary>
    public IReadOnlyCollection<string> AllowedTableChanges { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 维护窗口列表。
    /// </summary>
    public IReadOnlyCollection<SystemIntegrityMaintenanceWindow> MaintenanceWindows { get; init; } = Array.Empty<SystemIntegrityMaintenanceWindow>();

    /// <summary>
    /// 更新人。
    /// </summary>
    public string UpdatedBy { get; init; } = "system";

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 执行该命令所需角色。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = new[] { "admin" };

    /// <summary>
    /// 当前请求对应的系统保护操作类型。
    /// </summary>
    public SystemProtectionOperationKind ProtectionOperationKind => SystemProtectionOperationKind.Control;

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "SystemManagement";
}
