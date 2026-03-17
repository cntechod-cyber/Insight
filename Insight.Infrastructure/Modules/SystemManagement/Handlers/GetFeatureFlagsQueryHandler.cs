using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 功能开关列表查询处理器。
/// </summary>
public sealed class GetFeatureFlagsQueryHandler : IQueryHandler<GetFeatureFlagsQuery, IReadOnlyList<FeatureFlagValue>>
{
    /// <summary>
    /// 功能开关服务。
    /// </summary>
    private readonly IFeatureFlagService _featureFlagService;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化功能开关列表查询处理器实例。
    /// </summary>
    /// <param name="featureFlagService">功能开关服务。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public GetFeatureFlagsQueryHandler(IFeatureFlagService featureFlagService, ITimeProvider? timeProvider = null)
    {
        _featureFlagService = featureFlagService ?? throw new ArgumentNullException(nameof(featureFlagService));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理功能开关列表查询。
    /// </summary>
    /// <param name="query">查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>功能开关列表。</returns>
    public async Task<IResult<IReadOnlyList<FeatureFlagValue>>> HandleAsync(GetFeatureFlagsQuery query, CancellationToken cancellationToken = default)
    {
        IReadOnlyDictionary<string, bool> states = await _featureFlagService.GetStatesAsync(cancellationToken);
        DateTime checkedAtUtc = _timeProvider.UtcNow;
        IReadOnlyList<FeatureFlagValue> values = states
            .OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase)
            .Select(item => new FeatureFlagValue(item.Key, item.Value, checkedAtUtc))
            .ToArray();
        return Result<IReadOnlyList<FeatureFlagValue>>.Success(values);
    }
}
