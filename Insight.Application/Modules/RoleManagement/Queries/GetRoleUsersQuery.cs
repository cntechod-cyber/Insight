using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.RoleManagement.Queries;

/// <summary>
/// 按角色查询用户列表请求模型。
/// </summary>
public sealed class GetRoleUsersQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 角色名称。
    /// </summary>
    public string RoleName { get; init; } = string.Empty;

    /// <summary>
    /// 页码，从 1 开始。
    /// </summary>
    public int Page { get; init; } = 1;

    /// <summary>
    /// 每页大小。
    /// </summary>
    public int PageSize { get; init; } = 20;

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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "roles.read" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "RoleManagement";
}


