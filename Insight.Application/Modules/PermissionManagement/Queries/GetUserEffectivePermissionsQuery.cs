using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.PermissionManagement.Queries;

/// <summary>
/// 按用户查询最终权限集合请求模型。
/// </summary>
public sealed class GetUserEffectivePermissionsQuery :
    BaseQuery,
    IAuthenticatedRequest,
    IAuthorizedRequest,
    IRequiredPermissionRequest,
    IModuleProtectionAwareRequest
{
    /// <summary>
    /// 用户标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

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


