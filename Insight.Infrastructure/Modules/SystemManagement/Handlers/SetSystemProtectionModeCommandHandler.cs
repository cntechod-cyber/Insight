using Insight.Application.Core.Messaging.Commands;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Insight.Models.Enums;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 系统保护模式设置命令处理器。
/// </summary>
public sealed class SetSystemProtectionModeCommandHandler : ICommandHandler<SetSystemProtectionModeCommand, SystemProtectionModeResult>
{
    /// <summary>
    /// 系统保护状态存储接口。
    /// </summary>
    private readonly ISystemProtectionStateStore _stateStore;

    /// <summary>
    /// 时间提供者。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化系统保护模式设置命令处理器实例。
    /// </summary>
    /// <param name="stateStore">系统保护状态存储接口。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="timeProvider">时间提供者。</param>
    public SetSystemProtectionModeCommandHandler(
        ISystemProtectionStateStore stateStore,
        IUnitOfWork unitOfWork,
        ITimeProvider? timeProvider = null)
    {
        _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
        _ = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理系统保护模式设置命令。
    /// </summary>
    /// <param name="command">系统保护模式设置命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>系统保护模式设置结果。</returns>
    public Task<IResult<SystemProtectionModeResult>> HandleAsync(SetSystemProtectionModeCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Reason))
        {
            return Task.FromResult<IResult<SystemProtectionModeResult>>(
                Result<SystemProtectionModeResult>.Fail("变更原因不能为空。", "SYSTEM_PROTECTION_REASON_REQUIRED"));
        }

        DateTime changedAtUtc = _timeProvider.UtcNow;
        string changedBy = string.IsNullOrWhiteSpace(command.ChangedBy) ? "system" : command.ChangedBy.Trim();
        _stateStore.SetMode(command.Mode, command.Reason, changedAtUtc, changedBy);
        SystemProtectionModeResult result = new(command.Mode, command.Reason.Trim(), changedAtUtc, changedBy);
        return Task.FromResult<IResult<SystemProtectionModeResult>>(Result<SystemProtectionModeResult>.Success(result));
    }
}



