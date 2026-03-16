namespace Insight.Web.Core.Observability;

/// <summary>
/// 告警配置选项。
/// </summary>
public sealed class AlertingOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "Alerting";

    /// <summary>
    /// 是否启用告警评估。
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// 值班标识。
    /// </summary>
    public string OnCall { get; set; } = "platform-oncall";

    /// <summary>
    /// 告警评估间隔秒数。
    /// </summary>
    public int EvaluationIntervalSeconds { get; set; } = 30;

    /// <summary>
    /// 相同告警抑制窗口秒数。
    /// </summary>
    public int SuppressionWindowSeconds { get; set; } = 300;

    /// <summary>
    /// 告警规则。
    /// </summary>
    public AlertingRuleOptions Rules { get; set; } = new();
}


