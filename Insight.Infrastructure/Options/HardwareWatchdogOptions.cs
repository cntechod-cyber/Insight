namespace Insight.Infrastructure.Options;

/// <summary>
/// 硬件看门狗配置项。
/// </summary>
public sealed class HardwareWatchdogOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "HardwareWatchdog";

    /// <summary>
    /// 是否启用硬件看门狗。
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 轮询间隔秒数。
    /// </summary>
    public int IntervalSeconds { get; set; } = 60;

    /// <summary>
    /// 连续丢失心跳阈值。
    /// </summary>
    public int MissedHeartbeatThreshold { get; set; } = 2;
}
