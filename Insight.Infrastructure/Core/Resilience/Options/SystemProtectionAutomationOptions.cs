namespace Insight.Infrastructure.Core.Resilience.Options;

/// <summary>
/// 系统保护自动化配置选项。
/// </summary>
public sealed class SystemProtectionAutomationOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "SystemProtectionAutomation";

    /// <summary>
    /// 是否启用保护信号协调。
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// 是否自动应用保护模式切换。
    /// </summary>
    public bool AutoApplyModeChanges { get; set; }

    /// <summary>
    /// 信号聚合窗口秒数。
    /// </summary>
    public int SignalWindowSeconds { get; set; } = 300;

    /// <summary>
    /// 默认最小触发阈值。
    /// </summary>
    public int DefaultThreshold { get; set; } = 3;

    /// <summary>
    /// 允许触发保护模式变更建议的信号来源。
    /// </summary>
    public string[] AllowedSignalSources { get; set; } =
    {
        "operational-alerting",
        "system-integrity",
        "intrusion-detection",
        "runtime-health"
    };
}
