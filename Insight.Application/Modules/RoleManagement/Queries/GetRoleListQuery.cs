using Insight.Application.Interfaces;
using Insight.Application.Queries;

namespace Insight.Application.Modules.RoleManagement.Queries;

/// <summary>
/// 获取角色列表查询，封装角色查询条件与权限要求。
/// </summary>
public sealed class GetRoleListQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    /// <summary>
    /// 获取一个值，指示是否仅查询启用状态角色。
    /// </summary>
    public bool ActiveOnly { get; init; }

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
}
