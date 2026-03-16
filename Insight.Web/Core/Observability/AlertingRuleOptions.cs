namespace Insight.Web.Core.Observability;

/// <summary>
/// 告警规则配置选项。
/// </summary>
public sealed class AlertingRuleOptions
{
    /// <summary>
    /// 就绪探针异常率阈值。
    /// </summary>
    public double HealthReady5xxRateThreshold { get; set; } = 0.05d;

    /// <summary>
    /// RabbitMQ 发布失败率阈值。
    /// </summary>
    public double RabbitMqPublishFailureRateThreshold { get; set; } = 0.01d;

    /// <summary>
    /// API P95 时延阈值毫秒数。
    /// </summary>
    public int ApiP95LatencyMsThreshold { get; set; } = 300;

    /// <summary>
    /// API P99 时延阈值毫秒数。
    /// </summary>
    public int ApiP99LatencyMsThreshold { get; set; } = 800;

    /// <summary>
    /// 就绪探针异常率采样窗口大小。
    /// </summary>
    public int SampleWindowSize { get; set; } = 20;

    /// <summary>
    /// 告警最小样本量。
    /// </summary>
    public int MinSampleCount { get; set; } = 5;

    /// <summary>
    /// RabbitMQ 失败率统计窗口分钟数。
    /// </summary>
    public int RabbitMqLookbackMinutes { get; set; } = 10;
}


