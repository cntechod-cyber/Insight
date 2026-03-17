using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.SystemManagement.Queries;

/// <summary>
/// 获取系统安全检测事件查询。
/// </summary>
public sealed class GetSystemSecurityDetectionsQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, ISystemProtectionAwareRequest
{
    /// <summary>
    /// 查询数量上限。
    /// </summary>
    public int Limit { get; init; } = 20;

    /// <summary>
    /// 检测器筛选条件。
    /// </summary>
    public string? Detector { get; init; }

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 执行该查询所需角色。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = new[] { "admin" };

    /// <summary>
    /// 当前请求对应的系统保护操作类型。
    /// </summary>
    public SystemProtectionOperationKind ProtectionOperationKind => SystemProtectionOperationKind.Control;
}
