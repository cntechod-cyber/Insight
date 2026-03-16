using System;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Core.Messaging.Queries;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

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
    /// 时间提供器，用于输出特性时间戳。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化功能开关查询处理器实例。
    /// </summary>
    /// <param name="featureFlagService">功能开关服务。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public GetFeatureFlagQueryHandler(IFeatureFlagService featureFlagService, ITimeProvider? timeProvider = null)
    {
        _featureFlagService = featureFlagService ?? throw new ArgumentNullException(nameof(featureFlagService));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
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

        FeatureFlagValue value = new(normalizedFlag, enabled, _timeProvider.UtcNow);
        return Result<FeatureFlagValue>.Success(value);
    }
}


