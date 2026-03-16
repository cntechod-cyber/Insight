namespace Insight.Application.Models;

/// <summary>
/// 已签名许可证封装对象。
/// </summary>
public sealed class SignedLicenseEnvelope
{
    /// <summary>
    /// 许可证证书载荷。
    /// </summary>
    public string CertificatePayload { get; set; } = string.Empty;

    /// <summary>
    /// 许可证证书签名。
    /// </summary>
    public string CertificateSignature { get; set; } = string.Empty;
}