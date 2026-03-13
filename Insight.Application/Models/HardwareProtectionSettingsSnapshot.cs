namespace Insight.Application.Models;

/// <summary>
/// 硬件保护设置快照。
/// </summary>
public sealed class HardwareProtectionSettingsSnapshot
{
    /// <summary>
    /// 是否启用硬件保护行为。
    /// </summary>
    public bool HardwareGuardEnabled { get; init; } = true;

    /// <summary>
    /// 是否启用服务器硬件校验。
    /// </summary>
    public bool HardwareValidationEnabled { get; init; } = true;

    /// <summary>
    /// 是否启用运行期文件完整性校验。
    /// </summary>
    public bool RuntimeFileIntegrityCheckEnabled { get; init; } = true;

    /// <summary>
    /// 当检测器不可用或校验失败时是否按失败关闭处理。
    /// </summary>
    public bool FailClosedOnCheckError { get; init; } = true;

    /// <summary>
    /// 硬件基线文件路径。
    /// </summary>
    public string HardwareBaselineFilePath { get; init; } = "hardware-baseline.json";

    /// <summary>
    /// 当硬件基线不存在时是否自动初始化。
    /// </summary>
    public bool AutoInitializeHardwareBaseline { get; init; } = true;

    /// <summary>
    /// 是否启用文件完整性检查。
    /// </summary>
    public bool FileIntegrityEnabled { get; init; } = true;

    /// <summary>
    /// 启动阶段检测到完整性异常时是否阻断启动。
    /// </summary>
    public bool FailStartupOnIntegrityViolation { get; init; }

    /// <summary>
    /// 文件完整性基线文件路径。
    /// </summary>
    public string FileIntegrityBaselineFilePath { get; init; } = "integrity-baseline.json";

    /// <summary>
    /// 文件完整性问题最大报告数量。
    /// </summary>
    public int FileIntegrityMaxReportedIssues { get; init; } = 10;

    /// <summary>
    /// 是否启用硬件看门狗。
    /// </summary>
    public bool HardwareWatchdogEnabled { get; init; } = true;

    /// <summary>
    /// 硬件看门狗轮询间隔秒数。
    /// </summary>
    public int HardwareWatchdogIntervalSeconds { get; init; } = 60;

    /// <summary>
    /// 硬件看门狗连续丢失阈值。
    /// </summary>
    public int HardwareWatchdogMissedHeartbeatThreshold { get; init; } = 2;

    /// <summary>
    /// 最近更新时间（UTC）。
    /// </summary>
    public DateTime UpdatedAtUtc { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// 最近更新人。
    /// </summary>
    public string UpdatedBy { get; init; } = "configuration";
}