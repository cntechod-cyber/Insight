using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.UserProfileManagement.Commands;

/// <summary>
/// 设置用户扩展资料值命令。
/// </summary>
public sealed class SetUserProfileValueCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 用户标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 业务模块名称。
    /// </summary>
    public string ConsumerModuleName { get; init; } = string.Empty;

    /// <summary>
    /// 字段编码。
    /// </summary>
    public string FieldCode { get; init; } = string.Empty;

    /// <summary>
    /// 字段值。
    /// </summary>
    public string Value { get; init; } = string.Empty;

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 执行该命令所需角色（兼容字段）。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    /// <summary>
    /// 执行该命令所需权限。
    /// </summary>
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "userprofiles.write" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "UserProfileManagement";
}
