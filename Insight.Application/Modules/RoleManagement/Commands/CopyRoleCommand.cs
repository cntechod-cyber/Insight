using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.RoleManagement.Commands;

/// <summary>
/// 复制角色命令。
/// </summary>
public sealed class CopyRoleCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 源角色名称。
    /// </summary>
    public string SourceRoleName { get; init; } = string.Empty;

    /// <summary>
    /// 新角色名称。
    /// </summary>
    public string NewRoleName { get; init; } = string.Empty;

    /// <summary>
    /// 新角色描述。
    /// </summary>
    public string? Description { get; init; }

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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "roles.copy" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "RoleManagement";
}


