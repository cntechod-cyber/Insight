using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.PermissionManagement.Queries;

public sealed class GetRolePermissionTreeQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 角色名称。
    /// </summary>
    public string RoleName { get; init; } = string.Empty;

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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "permissions.read" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "PermissionManagement";
}


