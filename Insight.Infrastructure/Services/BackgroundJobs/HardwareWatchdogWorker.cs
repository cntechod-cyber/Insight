using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Infrastructure.Options;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Insight.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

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
    /// 看门狗状态存储接口。
    /// </summary>
    private readonly IHardwareWatchdogStatusStore? _statusStore;

    /// <summary>
    /// 外部许可证授权中心客户端。
    /// </summary>
    private readonly IExternalLicenseAuthorityClient? _externalLicenseAuthorityClient;

    /// <summary>
    /// 服务范围工厂。
    /// </summary>
    private readonly IServiceScopeFactory? _serviceScopeFactory;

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
        IHardwareProtectionSettingsStore? settingsStore = null,
        IHardwareWatchdogStatusStore? statusStore = null,
        IExternalLicenseAuthorityClient? externalLicenseAuthorityClient = null,
        IServiceScopeFactory? serviceScopeFactory = null)
    {
        _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
        _options = options?.Value ?? new HardwareWatchdogOptions();
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _hardwareDetector = hardwareDetector;
        _settingsStore = settingsStore;
        _statusStore = statusStore;
        _externalLicenseAuthorityClient = externalLicenseAuthorityClient;
        _serviceScopeFactory = serviceScopeFactory;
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
                ReportStatus(currentSettings, new HardwareWatchdogStatusSnapshot
                {
                    Enabled = false,
                    IntervalSeconds = currentSettings.HardwareWatchdogIntervalSeconds,
                    MissedHeartbeatThreshold = currentSettings.HardwareWatchdogMissedHeartbeatThreshold,
                    ConsecutiveMissedHeartbeats = 0,
                    LastCheckedAtUtc = DateTime.UtcNow,
                    CurrentConclusion = "Disabled",
                    LastTriggerReason = "watchdog disabled by configuration",
                    IsHealthy = true
                });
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
        HardwareProtectionSettingsSnapshot currentSettings = GetCurrentSettings();

        if (_hardwareDetector == null)
        {
            _missedHeartbeats++;
            ReportStatus(currentSettings, new HardwareWatchdogStatusSnapshot
            {
                Enabled = true,
                IntervalSeconds = currentSettings.HardwareWatchdogIntervalSeconds,
                MissedHeartbeatThreshold = missedThreshold,
                ConsecutiveMissedHeartbeats = _missedHeartbeats,
                LastCheckedAtUtc = DateTime.UtcNow,
                CurrentConclusion = "DetectorUnavailable",
                LastTriggerReason = "watchdog detector unavailable",
                IsHealthy = false
            });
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
                ReportStatus(currentSettings, new HardwareWatchdogStatusSnapshot
                {
                    Enabled = true,
                    IntervalSeconds = currentSettings.HardwareWatchdogIntervalSeconds,
                    MissedHeartbeatThreshold = missedThreshold,
                    ConsecutiveMissedHeartbeats = _missedHeartbeats,
                    LastCheckedAtUtc = DateTime.UtcNow,
                    CurrentConclusion = "FingerprintMissing",
                    LastTriggerReason = "watchdog fingerprint missing",
                    IsHealthy = false
                });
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
                ReportStatus(currentSettings, new HardwareWatchdogStatusSnapshot
                {
                    Enabled = true,
                    IntervalSeconds = currentSettings.HardwareWatchdogIntervalSeconds,
                    MissedHeartbeatThreshold = missedThreshold,
                    ConsecutiveMissedHeartbeats = 0,
                    LastCheckedAtUtc = DateTime.UtcNow,
                    LastObservedFingerprint = fingerprint,
                    CurrentConclusion = "Critical",
                    LastTriggerReason = integrityResult.AnomalyReason ?? "critical intrusion",
                    IsHealthy = false
                });
                _stateStore.SetMode(SystemProtectionMode.EmergencyLocked, integrityResult.AnomalyReason ?? "critical intrusion", DateTime.UtcNow, "watchdog");
                return;
            }

            if (integrityResult.Status == HardwareStatusEnum.Compromised)
            {
                ReportStatus(currentSettings, new HardwareWatchdogStatusSnapshot
                {
                    Enabled = true,
                    IntervalSeconds = currentSettings.HardwareWatchdogIntervalSeconds,
                    MissedHeartbeatThreshold = missedThreshold,
                    ConsecutiveMissedHeartbeats = 0,
                    LastCheckedAtUtc = DateTime.UtcNow,
                    LastObservedFingerprint = fingerprint,
                    CurrentConclusion = "Compromised",
                    LastTriggerReason = integrityResult.AnomalyReason ?? "hardware compromised",
                    IsHealthy = false
                });
                _stateStore.SetMode(SystemProtectionMode.ReadOnlyDegraded, integrityResult.AnomalyReason ?? "hardware compromised", DateTime.UtcNow, "watchdog");
                return;
            }

                ExternalLicenseHeartbeatResponse externalAuthorization = await ValidateExternalAuthorizationAsync(fingerprint, cancellationToken);
                if (!externalAuthorization.Authorized)
                {
                    ReportStatus(currentSettings, new HardwareWatchdogStatusSnapshot
                    {
                        Enabled = true,
                        IntervalSeconds = currentSettings.HardwareWatchdogIntervalSeconds,
                        MissedHeartbeatThreshold = missedThreshold,
                        ConsecutiveMissedHeartbeats = 0,
                        LastCheckedAtUtc = DateTime.UtcNow,
                        LastHeartbeatAtUtc = DateTime.UtcNow,
                        LastObservedFingerprint = fingerprint,
                        CurrentConclusion = externalAuthorization.Status,
                        LastTriggerReason = externalAuthorization.Message,
                        IsHealthy = false,
                        ExternalAuthorizationStatus = externalAuthorization.Status,
                        ExternalAuthorizationMessage = externalAuthorization.Message
                    });
                    _stateStore.SetMode(SystemProtectionMode.ReadOnlyDegraded, externalAuthorization.Message, DateTime.UtcNow, "watchdog-authority");
                    return;
                }

            ReportStatus(currentSettings, new HardwareWatchdogStatusSnapshot
            {
                Enabled = true,
                IntervalSeconds = currentSettings.HardwareWatchdogIntervalSeconds,
                MissedHeartbeatThreshold = missedThreshold,
                ConsecutiveMissedHeartbeats = 0,
                LastCheckedAtUtc = DateTime.UtcNow,
                LastHeartbeatAtUtc = DateTime.UtcNow,
                LastObservedFingerprint = fingerprint,
                CurrentConclusion = "Healthy",
                LastTriggerReason = string.Empty,
                IsHealthy = true,
                ExternalAuthorizationStatus = externalAuthorization.Status,
                ExternalAuthorizationMessage = externalAuthorization.Message
            });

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
            ReportStatus(currentSettings, new HardwareWatchdogStatusSnapshot
            {
                Enabled = true,
                IntervalSeconds = currentSettings.HardwareWatchdogIntervalSeconds,
                MissedHeartbeatThreshold = missedThreshold,
                ConsecutiveMissedHeartbeats = _missedHeartbeats,
                LastCheckedAtUtc = DateTime.UtcNow,
                CurrentConclusion = "HeartbeatMissing",
                LastTriggerReason = "watchdog heartbeat missing",
                IsHealthy = false
            });
            if (_missedHeartbeats >= missedThreshold)
            {
                _stateStore.SetMode(SystemProtectionMode.ReadOnlyDegraded, "watchdog heartbeat missing", DateTime.UtcNow, "watchdog");
            }
        }
    }

    private void ReportStatus(HardwareProtectionSettingsSnapshot settings, HardwareWatchdogStatusSnapshot snapshot)
    {
        snapshot.Enabled = snapshot.Enabled || settings.HardwareWatchdogEnabled;
        snapshot.IntervalSeconds = snapshot.IntervalSeconds > 0 ? snapshot.IntervalSeconds : settings.HardwareWatchdogIntervalSeconds;
        snapshot.MissedHeartbeatThreshold = snapshot.MissedHeartbeatThreshold > 0 ? snapshot.MissedHeartbeatThreshold : settings.HardwareWatchdogMissedHeartbeatThreshold;
        snapshot.ExternalAuthorizationStatus = string.IsNullOrWhiteSpace(snapshot.ExternalAuthorizationStatus)
            ? "NotConfigured"
            : snapshot.ExternalAuthorizationStatus;
        snapshot.ExternalAuthorizationMessage = string.IsNullOrWhiteSpace(snapshot.ExternalAuthorizationMessage)
            ? "当前版本未接入外部环境授权心跳；现有看门狗仅校验系统内部硬件、基线与巡检可用性。"
            : snapshot.ExternalAuthorizationMessage;
        snapshot.Source = "watchdog";
        _statusStore?.Report(snapshot);
    }

    private async Task<ExternalLicenseHeartbeatResponse> ValidateExternalAuthorizationAsync(string fingerprint, CancellationToken cancellationToken)
    {
        if (_externalLicenseAuthorityClient == null || _serviceScopeFactory == null)
        {
            return new ExternalLicenseHeartbeatResponse
            {
                Authorized = true,
                Status = "Disabled",
                Message = "外部授权心跳客户端未启用。",
                BoundHardwareFingerprint = fingerprint,
                CheckedAtUtc = DateTime.UtcNow
            };
        }

        await using AsyncServiceScope scope = _serviceScopeFactory.CreateAsyncScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        DateTime utcNow = DateTime.UtcNow;
        License? activeLicense = await dbContext.Licenses
            .AsNoTracking()
            .Where(x => x.Status == LicenseStatus.Active && x.ExpiresAt > utcNow)
            .OrderByDescending(x => x.ActivatedAt)
            .ThenByDescending(x => x.UpdatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (activeLicense == null)
        {
            return new ExternalLicenseHeartbeatResponse
            {
                Authorized = false,
                Status = "NoActiveLicense",
                Message = "当前服务器不存在可用于外部授权心跳的有效许可证。",
                BoundHardwareFingerprint = fingerprint,
                CheckedAtUtc = utcNow
            };
        }

        return await _externalLicenseAuthorityClient.ValidateHeartbeatAsync(new ExternalLicenseHeartbeatRequest
        {
            LicenseKey = activeLicense.LicenseKey,
            HardwareFingerprint = fingerprint,
            InstanceId = activeLicense.ServerHardwareFingerprint ?? Environment.MachineName,
            SentAtUtc = utcNow
        }, cancellationToken);
    }
}
