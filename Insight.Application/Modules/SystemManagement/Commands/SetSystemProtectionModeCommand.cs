using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Models.Enums;

namespace Insight.Application.Modules.SystemManagement.Commands;

/// <summary>
/// 设置系统保护模式命令。
/// </summary>
public sealed class SetSystemProtectionModeCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, ISystemProtectionAwareRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 目标系统保护模式。
    /// </summary>
    public SystemProtectionMode Mode { get; init; } = SystemProtectionMode.Normal;

    /// <summary>
    /// 模式切换原因。
    /// </summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>
    /// 触发变更的操作人。
    /// </summary>
    public string? ChangedBy { get; init; }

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
