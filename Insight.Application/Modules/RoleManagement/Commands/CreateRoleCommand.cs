using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.RoleManagement.Commands;

/// <summary>
/// 创建角色命令，封装角色创建所需参数与权限要求。
/// </summary>
public sealed class CreateRoleCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 角色名称。
    /// </summary>
    public string RoleName { get; init; } = string.Empty;

    /// <summary>
    /// 角色描述。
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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "roles.create" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "RoleManagement";
}


