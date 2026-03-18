using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.UserProfileManagement.Commands;

/// <summary>
/// 新增或更新用户扩展资料值引用命令。
/// </summary>
public sealed class UpsertUserProfileValueReferenceCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 业务模块名称。
    /// </summary>
    public string ConsumerModuleName { get; init; } = string.Empty;

    /// <summary>
    /// 用户标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 字段编码或别名编码。
    /// </summary>
    public string FieldCode { get; init; } = string.Empty;

    /// <summary>
    /// 业务类型。
    /// </summary>
    public string BusinessType { get; init; } = string.Empty;

    /// <summary>
    /// 业务标识。
    /// </summary>
    public string BusinessId { get; init; } = string.Empty;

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
