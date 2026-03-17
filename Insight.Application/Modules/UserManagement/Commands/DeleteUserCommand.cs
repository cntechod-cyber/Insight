using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.UserManagement.Commands;

/// <summary>
/// 删除用户命令，封装用户删除所需参数与权限要求。
/// </summary>
public sealed class DeleteUserCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 要删除的用户标识。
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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "users.delete" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "UserManagement";
}


