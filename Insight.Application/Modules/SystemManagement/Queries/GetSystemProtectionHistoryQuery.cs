using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.SystemManagement.Queries;

/// <summary>
/// 获取系统保护状态历史查询。
/// </summary>
public sealed class GetSystemProtectionHistoryQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest
{
    /// <summary>
    /// 查询数量上限。
    /// </summary>
    public int Limit { get; init; } = 20;

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 执行该查询所需角色。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = new[] { "admin" };
}


