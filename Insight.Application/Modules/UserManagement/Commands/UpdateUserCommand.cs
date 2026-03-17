using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.UserManagement.Commands;

/// <summary>
/// 更新用户命令，封装用户更新所需参数与权限要求。
/// </summary>
public sealed class UpdateUserCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 要更新的用户标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 用户显示名称。
    /// </summary>
    public string? DisplayName { get; init; }

    /// <summary>
    /// 用户邮箱地址。
    /// </summary>
    public string? Email { get; init; }

    /// <summary>
    /// 用户角色集合。
    /// </summary>
    public IReadOnlyCollection<string>? Roles { get; init; }

    /// <summary>
    /// 用户手机号。
    /// </summary>
    public string? PhoneNumber { get; init; }

    /// <summary>
    /// 用户头像地址。
    /// </summary>
    public string? AvatarUrl { get; init; }

    /// <summary>
    /// 部门标识。
    /// </summary>
    public int? DepartmentId { get; init; }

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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "users.update" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "UserManagement";
}


