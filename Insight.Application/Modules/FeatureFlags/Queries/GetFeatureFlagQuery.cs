using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.FeatureFlags.Queries;

/// <summary>
/// 查询功能开关命令模型。
/// </summary>
public sealed class GetFeatureFlagQuery : BaseQuery, IAuthenticatedRequest
{
    /// <summary>
    /// 功能开关名称。
    /// </summary>
    public string FlagName { get; init; } = string.Empty;

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;
}



