namespace Insight.LicenseIssuer.Models;

/// <summary>
/// 已签发许可证记录。
/// </summary>
public sealed class IssuedLicenseRecord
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
    /// 当前绑定的硬件指纹。
    /// </summary>
    public string BoundHardwareFingerprint { get; set; } = string.Empty;

    /// <summary>
    /// 签发时间（UTC）。
    /// </summary>
    public DateTime IssuedAtUtc { get; set; }

    /// <summary>
    /// 当前状态。
    /// </summary>
    public string Status { get; set; } = "Active";
}