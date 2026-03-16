namespace Insight.Application.Models;

/// <summary>
/// 在线签发许可证响应。
/// </summary>
public class LicenseIssuerIssueResponse
{
    /// <summary>
    /// 许可证编号。
    /// </summary>
    public string LicenseKey { get; set; } = string.Empty;

    /// <summary>
    /// 许可证证书载荷。
    /// </summary>
    public string CertificatePayload { get; set; } = string.Empty;

    /// <summary>
    /// 许可证证书签名。
    /// </summary>
    public string CertificateSignature { get; set; } = string.Empty;

    /// <summary>
    /// 加密许可证令牌。
    /// </summary>
    public string LicenseToken { get; set; } = string.Empty;

    /// <summary>
    /// 签发时间（UTC）。
    /// </summary>
    public DateTime IssuedAtUtc { get; set; }
}