using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.PermissionManagement.Commands;

/// <summary>
/// 授予角色权限命令。
/// </summary>
public sealed class GrantRolePermissionCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 角色名称。
    /// </summary>
    public string RoleName { get; init; } = string.Empty;

    /// <summary>
    /// 权限名称。
    /// </summary>
    public string PermissionName { get; init; } = string.Empty;

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 执行该命令所需角色（兼容字段）。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    /// <summary>
    /// 执行该命令所需权限。
    /// </summary>
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "permissions.grant" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "PermissionManagement";
}


