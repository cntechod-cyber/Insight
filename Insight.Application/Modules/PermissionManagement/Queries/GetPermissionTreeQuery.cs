using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.PermissionManagement.Queries;

/// <summary>
/// 权限树查询请求模型。
/// </summary>
public sealed class GetPermissionTreeQuery :
    BaseQuery,
    IAuthenticatedRequest,
    IAuthorizedRequest,
    IRequiredPermissionRequest,
    IModuleProtectionAwareRequest
{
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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "permissions.read" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "PermissionManagement";
}


