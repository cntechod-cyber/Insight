namespace Insight.Web.Core.Observability;

/// <summary>
/// 系统完整性维护窗口配置。
/// </summary>
public sealed class IntegrityMaintenanceWindowOptions
{
    /// <summary>
    /// 维护窗口开始时间（UTC）。
    /// </summary>
    public DateTime StartUtc { get; set; }

    /// <summary>
    /// 维护窗口结束时间（UTC）。
    /// </summary>
    public DateTime EndUtc { get; set; }

    /// <summary>
    /// 维护窗口说明。
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// 允许变更的目标列表。
    /// </summary>
    public string[] AllowedTargets { get; set; } = Array.Empty<string>();
}
