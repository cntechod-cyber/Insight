using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.PermissionManagement.Enums;

namespace Insight.Application.Modules.PermissionManagement.Commands;

/// <summary>
/// 批量授予角色权限命令。
/// </summary>
public sealed class BatchGrantRolePermissionsCommand :
    BaseCommand,
    IAuthenticatedRequest,
    IAuthorizedRequest,
    IRequiredPermissionRequest,
    IModuleProtectionAwareRequest
{
    /// <summary>
    /// 角色名称。
    /// </summary>
    public string RoleName { get; init; } = string.Empty;

    /// <summary>
    /// 权限名称集合。
    /// </summary>
    public IReadOnlyCollection<string> PermissionNames { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 资源键集合。
    /// </summary>
    public IReadOnlyCollection<string> ResourceKeys { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 分配模式。
    /// </summary>
    public PermissionGrantMode Mode { get; init; } = PermissionGrantMode.Replace;

    /// <summary>
    /// 是否在资源范围内反选。
    /// </summary>
    public bool InverseSelection { get; init; }

    /// <summary>
    /// 获取一个值，指示当前请求是否需要认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 获取执行请求所需角色集合。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    /// <summary>
    /// 获取执行请求所需权限集合。
    /// </summary>
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "permissions.grant" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "PermissionManagement";
}


