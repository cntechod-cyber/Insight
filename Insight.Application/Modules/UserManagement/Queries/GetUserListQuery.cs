using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.UserManagement.Queries;

/// <summary>
/// 用户列表查询请求模型。
/// </summary>
public sealed class GetUserListQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 是否仅查询启用用户。
    /// </summary>
    public bool ActiveOnly { get; init; }

    /// <summary>
    /// 部门标识。
    /// </summary>
    public int? DepartmentId { get; init; }

    /// <summary>
    /// 搜索关键字。
    /// </summary>
    public string? Keyword { get; init; }

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 执行该查询所需角色（兼容字段）。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    /// <summary>
    /// 执行该查询所需权限。
    /// </summary>
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "users.read" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "UserManagement";
}


