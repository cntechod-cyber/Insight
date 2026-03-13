namespace Insight.Models.Entities;

/// <summary>
/// 硬件保护设置实体。
/// </summary>
public sealed class HardwareProtectionSettings : BaseEntity
{
    /// <summary>
    /// 设置记录名称。
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 是否启用硬件保护行为。
    /// </summary>
    public bool HardwareGuardEnabled { get; set; } = true;

    /// <summary>
    /// 是否启用服务器硬件校验。
    /// </summary>
    public bool HardwareValidationEnabled { get; set; } = true;

    /// <summary>
    /// 是否启用运行期文件完整性校验。
    /// </summary>
    public bool RuntimeFileIntegrityCheckEnabled { get; set; } = true;

    /// <summary>
    /// 当检测器不可用或校验失败时是否按失败关闭处理。
    /// </summary>
    public bool FailClosedOnCheckError { get; set; } = true;

    /// <summary>
    /// 硬件基线文件路径。
    /// </summary>
    public string HardwareBaselineFilePath { get; set; } = "hardware-baseline.json";

    /// <summary>
    /// 当硬件基线不存在时是否自动初始化。
    /// </summary>
    public bool AutoInitializeHardwareBaseline { get; set; } = true;

    /// <summary>
    /// 是否启用文件完整性检查。
    /// </summary>
    public bool FileIntegrityEnabled { get; set; } = true;

    /// <summary>
    /// 是否在启动阶段遇到完整性异常时阻断启动。
    /// </summary>
    public bool FailStartupOnIntegrityViolation { get; set; }

    /// <summary>
    /// 文件完整性基线文件路径。
    /// </summary>
    public string FileIntegrityBaselineFilePath { get; set; } = "integrity-baseline.json";

    /// <summary>
    /// 文件完整性问题最大报告数量。
    /// </summary>
    public int FileIntegrityMaxReportedIssues { get; set; } = 10;

    /// <summary>
    /// 是否启用硬件看门狗。
    /// </summary>
    public bool HardwareWatchdogEnabled { get; set; } = true;

    /// <summary>
    /// 硬件看门狗轮询间隔秒数。
    /// </summary>
    public int HardwareWatchdogIntervalSeconds { get; set; } = 60;

    /// <summary>
    /// 硬件看门狗连续丢失阈值。
    /// </summary>
    public int HardwareWatchdogMissedHeartbeatThreshold { get; set; } = 2;

    /// <summary>
    /// 最近更新时间（UTC）。
    /// </summary>
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}