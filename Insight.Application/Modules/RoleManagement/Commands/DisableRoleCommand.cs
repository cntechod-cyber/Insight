using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.RoleManagement.Commands;

/// <summary>
/// 禁用角色命令，封装角色禁用所需参数与权限要求。
/// </summary>
public sealed class DisableRoleCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 要禁用的角色名称。
    /// </summary>
    public string RoleName { get; init; } = string.Empty;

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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "roles.disable" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "RoleManagement";
}


