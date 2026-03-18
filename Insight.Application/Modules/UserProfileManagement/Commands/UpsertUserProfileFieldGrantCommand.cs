using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.UserProfileManagement.Commands;

/// <summary>
/// 新增或更新用户扩展资料字段模块授权命令。
/// </summary>
public sealed class UpsertUserProfileFieldGrantCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 业务模块名称。
    /// </summary>
    public string ConsumerModuleName { get; init; } = string.Empty;

    /// <summary>
    /// 字段编码。
    /// </summary>
    public string FieldCode { get; init; } = string.Empty;

    /// <summary>
    /// 是否允许读取。
    /// </summary>
    public bool CanRead { get; init; }

    /// <summary>
    /// 是否允许写入。
    /// </summary>
    public bool CanWrite { get; init; }

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool IsEnabled { get; init; } = true;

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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "userprofiles.fields.manage" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "UserProfileManagement";
}
