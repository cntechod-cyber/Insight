namespace Insight.Web.Core.Observability;

/// <summary>
/// 网关层限流配置项。
/// </summary>
public sealed class GatewayRateLimitingOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "GatewayRateLimiting";

    /// <summary>
    /// 是否启用网关层限流。
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 固定窗口内允许的最大请求数。
    /// </summary>
    public int PermitLimit { get; set; } = 30;

    /// <summary>
    /// 固定窗口时长（秒）。
    /// </summary>
    public int WindowSeconds { get; set; } = 10;

    /// <summary>
    /// 队列中允许等待的请求数。
    /// </summary>
    public int QueueLimit { get; set; } = 0;
}


