using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.UserProfileManagement.Queries;

/// <summary>
/// 获取用户扩展资料查询。
/// </summary>
public sealed class GetUserProfileQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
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
    /// 指定读取的字段编码集合。
    /// </summary>
    public IReadOnlyCollection<string> FieldCodes { get; init; } = Array.Empty<string>();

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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "userprofiles.read" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "UserProfileManagement";
}
