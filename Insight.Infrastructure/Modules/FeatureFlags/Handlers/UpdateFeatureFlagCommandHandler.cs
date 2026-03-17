using Insight.Application.Modules.FeatureFlags.Commands;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;

namespace Insight.Infrastructure.Modules.FeatureFlags.Handlers;

/// <summary>
/// 更新功能开关命令处理器。
/// </summary>
public sealed class UpdateFeatureFlagCommandHandler : ICommandHandler<UpdateFeatureFlagCommand, FeatureFlagValue>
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
    /// 初始化更新功能开关命令处理器实例。
    /// </summary>
    /// <param name="featureFlagService">功能开关服务。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public UpdateFeatureFlagCommandHandler(IFeatureFlagService featureFlagService, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _featureFlagService = featureFlagService ?? throw new ArgumentNullException(nameof(featureFlagService));
        _ = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理更新功能开关命令。
    /// </summary>
    /// <param name="command">更新功能开关命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新结果。</returns>
    public async Task<IResult<FeatureFlagValue>> HandleAsync(UpdateFeatureFlagCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.FlagName))
        {
            return Result<FeatureFlagValue>.Fail("功能标识不能为空。", "FEATURE_FLAG_REQUIRED");
        }

        string normalizedFlag = command.FlagName.Trim();
        bool? updatedState = await _featureFlagService.UpdateAsync(normalizedFlag, command.Enabled, cancellationToken);
        if (!updatedState.HasValue)
        {
            return Result<FeatureFlagValue>.Fail("功能开关不存在。", "FEATURE_FLAG_NOT_FOUND");
        }

        FeatureFlagValue value = new(normalizedFlag, updatedState.Value, _timeProvider.UtcNow);
        return Result<FeatureFlagValue>.Success(value);
    }
}
