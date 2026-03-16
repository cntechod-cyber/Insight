namespace Insight.Application.Models;

/// <summary>
/// 在线签发许可证请求。
/// </summary>
public class LicenseIssuerIssueRequest
{
    /// <summary>
    /// 许可证编号。
    /// </summary>
    public string LicenseKey { get; set; } = string.Empty;

    /// <summary>
    /// 到期时间（UTC）。
    /// </summary>
    public DateTime ExpiresAtUtc { get; set; }

    /// <summary>
    /// 授权模块。
    /// </summary>
    public string? Modules { get; set; }

    /// <summary>
    /// 授权功能。
    /// </summary>
    public string? Features { get; set; }

    /// <summary>
    /// 最大节点数。
    /// </summary>
    public int? MaxNodes { get; set; }

    /// <summary>
    /// 每日请求额度。
    /// </summary>
    public int? MaxDailyRequests { get; set; }

    /// <summary>
    /// 并发会话额度。
    /// </summary>
    public int? MaxConcurrentSessions { get; set; }

    /// <summary>
    /// 预绑定硬件指纹。
    /// </summary>
    public string? PreferredHardwareFingerprint { get; set; }
}