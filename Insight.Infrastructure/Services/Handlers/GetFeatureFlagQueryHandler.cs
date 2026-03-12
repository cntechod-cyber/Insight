using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 功能开关查询处理器。
/// </summary>
public class GetFeatureFlagQueryHandler : IQueryHandler<GetFeatureFlagQuery, FeatureFlagValue>
{
    /// <summary>
    /// 功能开关服务。
    /// </summary>
    private readonly IFeatureFlagService _featureFlagService;

    /// <summary>
    /// 初始化功能开关查询处理器实例。
    /// </summary>
    /// <param name="featureFlagService">功能开关服务。</param>
    public GetFeatureFlagQueryHandler(IFeatureFlagService featureFlagService)
    {
        _featureFlagService = featureFlagService ?? throw new ArgumentNullException(nameof(featureFlagService));
    }

    /// <summary>
    /// 处理功能开关查询并返回开关值。
    /// </summary>
    /// <param name="query">功能开关查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>功能开关查询结果。</returns>
    public async Task<IResult<FeatureFlagValue>> HandleAsync(GetFeatureFlagQuery query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.FlagName))
        {
            return Result<FeatureFlagValue>.Fail("功能标识不能为空。", "FEATURE_FLAG_REQUIRED");
        }

        string normalizedFlag = query.FlagName.Trim();
        bool enabled = await _featureFlagService.IsEnabledAsync(normalizedFlag, cancellationToken);

        FeatureFlagValue value = new(normalizedFlag, enabled, global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow);
        return Result<FeatureFlagValue>.Success(value);
    }
}
