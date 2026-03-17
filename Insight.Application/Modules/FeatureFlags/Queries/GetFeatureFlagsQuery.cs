using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.FeatureFlags.Queries;

/// <summary>
/// 查询全部功能开关列表。
/// </summary>
public sealed class GetFeatureFlagsQuery : BaseQuery, IAuthenticatedRequest
{
    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;
}
