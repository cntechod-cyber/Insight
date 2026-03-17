using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.PermissionManagement.Enums;

namespace Insight.Application.Modules.PermissionManagement.Commands;

/// <summary>
/// 新增或更新权限资源命令。
/// </summary>
public sealed class UpsertPermissionResourceCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 资源唯一键。
    /// </summary>
    public string ResourceKey { get; init; } = string.Empty;

    /// <summary>
    /// 资源名称。
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 资源显示名称。
    /// </summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// 资源类型。
    /// </summary>
    public PermissionResourceType ResourceType { get; init; }

    /// <summary>
    /// 所属模块标识。
    /// </summary>
    public string Module { get; init; } = string.Empty;

    /// <summary>
    /// 权限名称。
    /// </summary>
    public string? PermissionName { get; init; }

    /// <summary>
    /// 上级资源键。
    /// </summary>
    public string? ParentResourceKey { get; init; }

    /// <summary>
    /// 是否需要身份认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 必需的角色集合。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    /// <summary>
    /// 必需的权限集合。
    /// </summary>
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "permissions.grant" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "PermissionManagement";
}


