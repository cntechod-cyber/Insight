using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.SystemManagement.Queries;

/// <summary>
/// 获取系统保护状态查询。
/// </summary>
public sealed class GetSystemProtectionStateQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest
{
    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 执行该查询所需角色。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = new[] { "admin" };
}



