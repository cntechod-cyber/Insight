namespace Insight.Web.Models;

/// <summary>
/// 授权激活接口请求模型。
/// </summary>
public sealed class ActivateLicenseRequest
{
    /// <summary>
    /// 授权码。
    /// </summary>
    public string LicenseKey { get; init; } = string.Empty;

    /// <summary>
    /// 幂等键。
    /// </summary>
    public string IdempotencyKey { get; init; } = string.Empty;

    /// <summary>
    /// 许可证令牌。
    /// </summary>
    public string? LicenseToken { get; init; }

    /// <summary>
    /// 许可证证书载荷。
    /// </summary>
    public string? CertificatePayload { get; init; }

    /// <summary>
    /// 许可证证书签名。
    /// </summary>
    public string? CertificateSignature { get; init; }
}
