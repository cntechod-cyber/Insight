using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Infrastructure.Options;
using Insight.Models.Enums;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Services.BackgroundJobs;

/// <summary>
/// 硬件看门狗后台任务。
/// </summary>
public sealed class HardwareWatchdogWorker : BackgroundService
{
    /// <summary>
    /// 服务器硬件检测器。
    /// </summary>
    private readonly IServerHardwareDetector? _hardwareDetector;

    /// <summary>
    /// 系统保护状态存储接口。
    /// </summary>
    private readonly ISystemProtectionStateStore _stateStore;

    /// <summary>
    /// 看门狗配置项。
    /// </summary>
    private readonly HardwareWatchdogOptions _options;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<HardwareWatchdogWorker> _logger;

    /// <summary>
    /// 硬件保护设置存储接口。
    /// </summary>
    private readonly IHardwareProtectionSettingsStore? _settingsStore;

    /// <summary>
    /// 连续丢失心跳次数。
    /// </summary>
    private int _missedHeartbeats;

    /// <summary>
    /// 初始化硬件看门狗后台任务实例。
    /// </summary>
    /// <param name="stateStore">系统保护状态存储接口。</param>
    /// <param name="options">看门狗配置项。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="hardwareDetector">服务器硬件检测器。</param>
    public HardwareWatchdogWorker(
        ISystemProtectionStateStore stateStore,
        IOptions<HardwareWatchdogOptions> options,
        ILogger<HardwareWatchdogWorker> logger,
        IServerHardwareDetector? hardwareDetector = null,
        IHardwareProtectionSettingsStore? settingsStore = null)
    {
        _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
        _options = options?.Value ?? new HardwareWatchdogOptions();
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _hardwareDetector = hardwareDetector;
        _settingsStore = settingsStore;
    }

    /// <summary>
    /// 后台执行入口。
    /// </summary>
    /// <param name="stoppingToken">停止令牌。</param>
    /// <returns>异步任务。</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            HardwareProtectionSettingsSnapshot currentSettings = GetCurrentSettings();
            if (!currentSettings.HardwareWatchdogEnabled)
            {
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                continue;
            }

            int intervalSeconds = Math.Max(5, currentSettings.HardwareWatchdogIntervalSeconds);
            int missedThreshold = Math.Max(1, currentSettings.HardwareWatchdogMissedHeartbeatThreshold);
            await CheckOnceAsync(missedThreshold, stoppingToken);
            await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken);
        }
    }

    /// <summary>
    /// 获取当前硬件看门狗设置。
    /// </summary>
    /// <returns>硬件保护设置快照。</returns>
    private HardwareProtectionSettingsSnapshot GetCurrentSettings()
    {
        return _settingsStore?.GetCurrent() ?? new HardwareProtectionSettingsSnapshot
        {
            HardwareWatchdogEnabled = _options.Enabled,
            HardwareWatchdogIntervalSeconds = _options.IntervalSeconds,
            HardwareWatchdogMissedHeartbeatThreshold = _options.MissedHeartbeatThreshold
        };
    }

    /// <summary>
    /// 执行一次硬件看门狗检查。
    /// </summary>
    /// <param name="missedThreshold">连续丢失阈值。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>异步任务。</returns>
    private async Task CheckOnceAsync(int missedThreshold, CancellationToken cancellationToken)
    {
        if (_hardwareDetector == null)
        {
            _missedHeartbeats++;
            if (_missedHeartbeats >= missedThreshold)
            {
                _stateStore.SetMode(SystemProtectionMode.ReadOnlyDegraded, "watchdog detector unavailable", DateTime.UtcNow, "watchdog");
            }

            return;
        }

        try
        {
            ServerHardwareSnapshot snapshot = await _hardwareDetector.CaptureHardwareStateAsync(cancellationToken);
            string? fingerprint = snapshot.Fingerprint;
            if (string.IsNullOrWhiteSpace(fingerprint))
            {
                _missedHeartbeats++;
                if (_missedHeartbeats >= missedThreshold)
                {
                    _stateStore.SetMode(SystemProtectionMode.ReadOnlyDegraded, "watchdog fingerprint missing", DateTime.UtcNow, "watchdog");
                }

                return;
            }

            _missedHeartbeats = 0;
            ServerHardwareIntegrityResult integrityResult = _hardwareDetector.VerifyHardwareIntegrity(snapshot);
            if (integrityResult.Status == HardwareStatusEnum.Critical)
            {
                _stateStore.SetMode(SystemProtectionMode.EmergencyLocked, integrityResult.AnomalyReason ?? "critical intrusion", DateTime.UtcNow, "watchdog");
                return;
            }

            if (integrityResult.Status == HardwareStatusEnum.Compromised)
            {
                _stateStore.SetMode(SystemProtectionMode.ReadOnlyDegraded, integrityResult.AnomalyReason ?? "hardware compromised", DateTime.UtcNow, "watchdog");
                return;
            }

            if (_stateStore.GetCurrent().Mode == SystemProtectionMode.Normal)
            {
                return;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "hardware watchdog check failed");
            _missedHeartbeats++;
            if (_missedHeartbeats >= missedThreshold)
            {
                _stateStore.SetMode(SystemProtectionMode.ReadOnlyDegraded, "watchdog heartbeat missing", DateTime.UtcNow, "watchdog");
            }
        }
    }
}
