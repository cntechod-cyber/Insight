using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Services.Security;

/// <summary>
/// 内存版硬件看门狗状态存储。
/// </summary>
public sealed class InMemoryHardwareWatchdogStatusStore : IHardwareWatchdogStatusStore
{
    private readonly object _syncRoot = new();
    private HardwareWatchdogStatusSnapshot _current;

    /// <summary>
    /// 初始化看门狗状态存储。
    /// </summary>
    /// <param name="options">看门狗默认配置。</param>
    public InMemoryHardwareWatchdogStatusStore(IOptions<HardwareWatchdogOptions> options)
    {
        HardwareWatchdogOptions resolved = options?.Value ?? new HardwareWatchdogOptions();
        _current = new HardwareWatchdogStatusSnapshot
        {
            Enabled = resolved.Enabled,
            IntervalSeconds = resolved.IntervalSeconds,
            MissedHeartbeatThreshold = resolved.MissedHeartbeatThreshold,
            CurrentConclusion = resolved.Enabled ? "NotStarted" : "Disabled",
            IsHealthy = resolved.Enabled == false,
            LastTriggerReason = resolved.Enabled ? string.Empty : "watchdog disabled by configuration"
        };
    }

    /// <inheritdoc />
    public HardwareWatchdogStatusSnapshot GetCurrent()
    {
        lock (_syncRoot)
        {
            return new HardwareWatchdogStatusSnapshot
            {
                Enabled = _current.Enabled,
                IntervalSeconds = _current.IntervalSeconds,
                MissedHeartbeatThreshold = _current.MissedHeartbeatThreshold,
                ConsecutiveMissedHeartbeats = _current.ConsecutiveMissedHeartbeats,
                LastCheckedAtUtc = _current.LastCheckedAtUtc,
                LastHeartbeatAtUtc = _current.LastHeartbeatAtUtc,
                LastObservedFingerprint = _current.LastObservedFingerprint,
                CurrentConclusion = _current.CurrentConclusion,
                LastTriggerReason = _current.LastTriggerReason,
                IsHealthy = _current.IsHealthy,
                ExternalAuthorizationStatus = _current.ExternalAuthorizationStatus,
                ExternalAuthorizationMessage = _current.ExternalAuthorizationMessage,
                Source = _current.Source
            };
        }
    }

    /// <inheritdoc />
    public void Report(HardwareWatchdogStatusSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        lock (_syncRoot)
        {
            _current = snapshot;
        }
    }
}