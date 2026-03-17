using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.UserManagement.Models;

namespace Insight.Application.Modules.UserManagement.Commands;

/// <summary>
/// 批量导入用户命令。
/// </summary>
public sealed class ImportUsersCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 导入用户列表。
    /// </summary>
    public IReadOnlyCollection<ImportUserItem> Users { get; init; } = Array.Empty<ImportUserItem>();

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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "users.update" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "UserManagement";
}


