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
    /// 硬件指纹。
    /// </summary>
    public string HardwareFingerprint { get; init; } = string.Empty;

    /// <summary>
    /// 幂等键。
    /// </summary>
    public string IdempotencyKey { get; init; } = string.Empty;
}
