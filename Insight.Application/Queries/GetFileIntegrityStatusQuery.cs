using Insight.Application.Interfaces;

namespace Insight.Application.Queries;

/// <summary>
/// 获取文件完整性状态查询。
/// </summary>
public sealed class GetFileIntegrityStatusQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest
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