using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.RoleManagement.Commands;

/// <summary>
/// 更新角色命令，封装角色更新所需参数与权限要求。
/// </summary>
public sealed class UpdateRoleCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 要更新的角色名称。
    /// </summary>
    public string RoleName { get; init; } = string.Empty;

    /// <summary>
    /// 新角色名称。
    /// </summary>
    public string? NewRoleName { get; init; }

    /// <summary>
    /// 新角色描述。
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// 角色数据范围。
    /// </summary>
    public string? DataScope { get; init; }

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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "roles.update" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "RoleManagement";
}


