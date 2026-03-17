using Insight.Application.Modules.FeatureFlags.Commands;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;

namespace Insight.Infrastructure.Modules.FeatureFlags.Handlers;

/// <summary>
/// 删除功能开关命令处理器。
/// </summary>
public sealed class DeleteFeatureFlagCommandHandler : ICommandHandler<DeleteFeatureFlagCommand, bool>
{
    /// <summary>
    /// 功能开关服务。
    /// </summary>
    private readonly IFeatureFlagService _featureFlagService;

    /// <summary>
    /// 初始化删除功能开关命令处理器实例。
    /// </summary>
    /// <param name="featureFlagService">功能开关服务。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public DeleteFeatureFlagCommandHandler(IFeatureFlagService featureFlagService, IUnitOfWork unitOfWork)
    {
        _featureFlagService = featureFlagService ?? throw new ArgumentNullException(nameof(featureFlagService));
        _ = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    /// <summary>
    /// 处理删除功能开关命令。
    /// </summary>
    /// <param name="command">删除功能开关命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除结果。</returns>
    public async Task<IResult<bool>> HandleAsync(DeleteFeatureFlagCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.FlagName))
        {
            return Result<bool>.Fail("功能标识不能为空。", "FEATURE_FLAG_REQUIRED");
        }

        bool deleted = await _featureFlagService.DeleteAsync(command.FlagName.Trim(), cancellationToken);
        if (!deleted)
        {
            return Result<bool>.Fail("功能开关不存在。", "FEATURE_FLAG_NOT_FOUND");
        }

        return Result<bool>.Success(true);
    }
}
