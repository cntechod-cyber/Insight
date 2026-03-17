namespace Insight.Web.Core.Observability;

/// <summary>
/// 运行时健康检测配置选项。
/// </summary>
public sealed class RuntimeHealthOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "RuntimeHealth";

    /// <summary>
    /// 是否启用运行时健康检测。
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// 评估间隔秒数。
    /// </summary>
    public int EvaluationIntervalSeconds { get; set; } = 30;

    /// <summary>
    /// 心跳停滞阈值秒数。
    /// </summary>
    public int HeartbeatStallThresholdSeconds { get; set; } = 120;

    /// <summary>
    /// 进度停滞阈值秒数。
    /// </summary>
    public int ProgressStallThresholdSeconds { get; set; } = 180;

    /// <summary>
    /// 判定进度停滞所需的最小积压量。
    /// </summary>
    public int MinimumBacklogForProgressStall { get; set; } = 1;

    /// <summary>
    /// 外部依赖连续失败阈值。
    /// </summary>
    public int DependencyFailureThreshold { get; set; } = 3;

    /// <summary>
    /// 告警抑制窗口秒数。
    /// </summary>
    public int SuppressionWindowSeconds { get; set; } = 300;
}
