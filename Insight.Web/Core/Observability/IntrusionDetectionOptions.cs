namespace Insight.Web.Core.Observability;

/// <summary>
/// 入侵检测配置选项。
/// </summary>
public sealed class IntrusionDetectionOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "IntrusionDetection";

    /// <summary>
    /// 是否启用入侵检测。
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// 检测轮询间隔秒数。
    /// </summary>
    public int EvaluationIntervalSeconds { get; set; } = 30;

    /// <summary>
    /// 相同告警抑制窗口秒数。
    /// </summary>
    public int SuppressionWindowSeconds { get; set; } = 300;

    /// <summary>
    /// 策略文件存储路径。
    /// </summary>
    public string PolicyStoragePath { get; set; } = "App_Data/intrusion-detection-policy.json";

    /// <summary>
    /// 请求观测保留窗口秒数。
    /// </summary>
    public int RetentionSeconds { get; set; } = 900;

    /// <summary>
    /// 入侵分析回看窗口秒数。
    /// </summary>
    public int LookbackSeconds { get; set; } = 120;

    /// <summary>
    /// 单个来源 IP 的请求爆发阈值。
    /// </summary>
    public int RequestsPerIpThreshold { get; set; } = 120;

    /// <summary>
    /// 敏感路径探测次数阈值。
    /// </summary>
    public int SensitiveEndpointProbeThreshold { get; set; } = 5;

    /// <summary>
    /// 敏感路径探测的最小不同路径数阈值。
    /// </summary>
    public int DistinctSensitivePathThreshold { get; set; } = 3;

    /// <summary>
    /// 异常来源 IP 的可疑请求阈值。
    /// </summary>
    public int SuspiciousRequestThreshold { get; set; } = 8;

    /// <summary>
    /// 异常来源 IP 的最小不同路径阈值。
    /// </summary>
    public int DistinctSuspiciousPathThreshold { get; set; } = 4;

    /// <summary>
    /// 敏感路径前缀列表。
    /// </summary>
    public string[] SensitivePathPrefixes { get; set; } =
    {
        "/api/system",
        "/api/v1/system",
        "/api/auth",
        "/api/v1/auth",
        "/health",
        "/swagger"
    };

    /// <summary>
    /// 可信客户端 IP 列表。
    /// </summary>
    public string[] TrustedClientIps { get; set; } = Array.Empty<string>();

    /// <summary>
    /// 内部扫描器标识列表。
    /// </summary>
    public string[] InternalScannerTokens { get; set; } = Array.Empty<string>();

    /// <summary>
    /// 允许探测的路径列表。
    /// </summary>
    public string[] AllowedProbePaths { get; set; } =
    {
        "/health/live",
        "/health/ready",
        "/health"
    };
}
