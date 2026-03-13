namespace Insight.Application.Models;

/// <summary>
/// 硬件看门狗状态快照。
/// </summary>
public sealed class HardwareWatchdogStatusSnapshot
{
    /// <summary>
    /// 是否启用看门狗。
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// 轮询间隔秒数。
    /// </summary>
    public int IntervalSeconds { get; set; }

    /// <summary>
    /// 丢失心跳阈值。
    /// </summary>
    public int MissedHeartbeatThreshold { get; set; }

    /// <summary>
    /// 当前连续丢失心跳次数。
    /// </summary>
    public int ConsecutiveMissedHeartbeats { get; set; }

    /// <summary>
    /// 最近检查时间（UTC）。
    /// </summary>
    public DateTime? LastCheckedAtUtc { get; set; }

    /// <summary>
    /// 最近一次成功心跳时间（UTC）。
    /// </summary>
    public DateTime? LastHeartbeatAtUtc { get; set; }

    /// <summary>
    /// 最近一次观察到的硬件指纹。
    /// </summary>
    public string LastObservedFingerprint { get; set; } = string.Empty;

    /// <summary>
    /// 当前巡检结论。
    /// </summary>
    public string CurrentConclusion { get; set; } = "NotStarted";

    /// <summary>
    /// 最近一次触发原因。
    /// </summary>
    public string LastTriggerReason { get; set; } = string.Empty;

    /// <summary>
    /// 是否健康。
    /// </summary>
    public bool IsHealthy { get; set; }

    /// <summary>
    /// 外部授权状态。
    /// </summary>
    public string ExternalAuthorizationStatus { get; set; } = "NotConfigured";

    /// <summary>
    /// 外部授权说明。
    /// </summary>
    public string ExternalAuthorizationMessage { get; set; } = "当前版本未接入外部环境授权心跳；现有看门狗只校验系统内部硬件与运行环境。";

    /// <summary>
    /// 状态来源。
    /// </summary>
    public string Source { get; set; } = "watchdog";
}