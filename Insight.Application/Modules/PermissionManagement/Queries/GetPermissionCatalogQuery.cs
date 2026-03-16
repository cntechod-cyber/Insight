using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Messaging.Queries;

namespace Insight.Application.Modules.PermissionManagement.Queries;

/// <summary>
/// 权限目录查询请求模型。
/// </summary>
public sealed class GetPermissionCatalogQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "permissions.read" };
}


