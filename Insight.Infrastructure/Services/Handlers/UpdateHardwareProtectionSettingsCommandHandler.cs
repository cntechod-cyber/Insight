using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 更新硬件保护设置命令处理器。
/// </summary>
public sealed class UpdateHardwareProtectionSettingsCommandHandler : ICommandHandler<UpdateHardwareProtectionSettingsCommand, HardwareProtectionSettingsSnapshot>
{
    /// <summary>
    /// 硬件保护设置存储接口。
    /// </summary>
    private readonly IHardwareProtectionSettingsStore _settingsStore;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化命令处理器实例。
    /// </summary>
    /// <param name="settingsStore">硬件保护设置存储接口。</param>
    /// <param name="timeProvider">时间提供器。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public UpdateHardwareProtectionSettingsCommandHandler(
        IHardwareProtectionSettingsStore settingsStore,
        ITimeProvider timeProvider,
        IUnitOfWork unitOfWork)
    {
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _ = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    /// <summary>
    /// 处理命令并保存硬件保护设置。
    /// </summary>
    /// <param name="command">命令对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新后的硬件保护设置快照。</returns>
    public Task<IResult<HardwareProtectionSettingsSnapshot>> HandleAsync(UpdateHardwareProtectionSettingsCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        HardwareProtectionSettingsSnapshot snapshot = new()
        {
            HardwareGuardEnabled = command.HardwareGuardEnabled,
            HardwareValidationEnabled = command.HardwareValidationEnabled,
            RuntimeFileIntegrityCheckEnabled = command.RuntimeFileIntegrityCheckEnabled,
            FailClosedOnCheckError = command.FailClosedOnCheckError,
            HardwareBaselineFilePath = command.HardwareBaselineFilePath.Trim(),
            AutoInitializeHardwareBaseline = command.AutoInitializeHardwareBaseline,
            FileIntegrityEnabled = command.FileIntegrityEnabled,
            FailStartupOnIntegrityViolation = command.FailStartupOnIntegrityViolation,
            FileIntegrityBaselineFilePath = command.FileIntegrityBaselineFilePath.Trim(),
            FileIntegrityMaxReportedIssues = Math.Max(1, command.FileIntegrityMaxReportedIssues),
            HardwareWatchdogEnabled = command.HardwareWatchdogEnabled,
            HardwareWatchdogIntervalSeconds = Math.Max(5, command.HardwareWatchdogIntervalSeconds),
            HardwareWatchdogMissedHeartbeatThreshold = Math.Max(1, command.HardwareWatchdogMissedHeartbeatThreshold),
            UpdatedAtUtc = _timeProvider.UtcNow,
            UpdatedBy = string.IsNullOrWhiteSpace(command.ChangedBy) ? "system" : command.ChangedBy.Trim()
        };

        _settingsStore.SetCurrent(snapshot, snapshot.UpdatedBy, snapshot.UpdatedAtUtc);
        return Task.FromResult<IResult<HardwareProtectionSettingsSnapshot>>(Result<HardwareProtectionSettingsSnapshot>.Success(snapshot));
    }
}