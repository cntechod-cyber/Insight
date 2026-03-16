namespace Insight.Web.Models;

/// <summary>
/// 在线签发许可证请求。
/// </summary>
public sealed class IssueOnlineLicenseRequest
{
    /// <summary>
    /// 许可证编号。
    /// </summary>
    public string LicenseKey { get; init; } = string.Empty;

    /// <summary>
    /// 到期时间（UTC）。
    /// </summary>
    public DateTime ExpiresAtUtc { get; init; }

    /// <summary>
    /// 授权模块。
    /// </summary>
    public string? Modules { get; init; }

    /// <summary>
    /// 授权功能。
    /// </summary>
    public string? Features { get; init; }

    /// <summary>
    /// 最大节点数。
    /// </summary>
    public int? MaxNodes { get; init; }

    /// <summary>
    /// 每日请求额度。
    /// </summary>
    public int? MaxDailyRequests { get; init; }

    /// <summary>
    /// 并发会话额度。
    /// </summary>
    public int? MaxConcurrentSessions { get; init; }

    /// <summary>
    /// 是否绑定当前服务器硬件指纹。
    /// </summary>
    public bool BindCurrentHardwareFingerprint { get; init; } = true;

    /// <summary>
    /// 指定的硬件指纹。
    /// </summary>
    public string? PreferredHardwareFingerprint { get; init; }

    /// <summary>
    /// 是否自动激活。
    /// </summary>
    public bool AutoActivate { get; init; } = true;

    /// <summary>
    /// 自动激活幂等键。
    /// </summary>
    public string? ActivationIdempotencyKey { get; init; }
}