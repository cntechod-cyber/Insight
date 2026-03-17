using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.DepartmentManagement.Queries;

/// <summary>
/// 部门列表查询请求。
/// </summary>
public sealed class GetDepartmentListQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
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

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "DepartmentManagement";
}


