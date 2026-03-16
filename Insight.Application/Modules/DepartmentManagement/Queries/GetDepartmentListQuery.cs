using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Messaging.Queries;

namespace Insight.Application.Modules.DepartmentManagement.Queries;

/// <summary>
/// 部门列表查询请求。
/// </summary>
public sealed class GetDepartmentListQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    /// <summary>
    /// 是否包含禁用部门。
    /// </summary>
    public bool IncludeInactive { get; init; }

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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "departments.read" };
}


