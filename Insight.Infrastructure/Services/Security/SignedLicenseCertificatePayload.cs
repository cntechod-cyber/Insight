namespace Insight.Infrastructure.Services.Security;

/// <summary>
/// 已签名许可证证书载荷模型。
/// </summary>
public sealed class SignedLicenseCertificatePayload
{
    /// <summary>
    /// 证书中的许可证标识。
    /// </summary>
    public string LicenseKey { get; set; } = string.Empty;

    /// <summary>
    /// 证书中的过期时间（UTC）。
    /// </summary>
    public DateTime ExpiresAtUtc { get; set; }

    /// <summary>
    /// 证书中的授权模块集合（逗号分隔）。
    /// </summary>
    public string? Modules { get; set; }

    /// <summary>
    /// 证书中的授权功能集合（逗号分隔）。
    /// </summary>
    public string? Features { get; set; }

    /// <summary>
    /// 证书中的最大节点数限制。
    /// </summary>
    public int? MaxNodes { get; set; }

    /// <summary>
    /// 证书中的每日请求配额。
    /// </summary>
    public int? MaxDailyRequests { get; set; }

    /// <summary>
    /// 证书中的并发会话配额。
    /// </summary>
    public int? MaxConcurrentSessions { get; set; }
}
