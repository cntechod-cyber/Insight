using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.PermissionManagement.Queries;

/// <summary>
/// 权限目录查询请求模型。
/// </summary>
public sealed class GetPermissionCatalogQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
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

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "PermissionManagement";
}


