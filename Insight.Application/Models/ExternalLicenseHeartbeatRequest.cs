namespace Insight.Application.Models;

/// <summary>
/// 外部许可证授权心跳请求。
/// </summary>
public sealed class ExternalLicenseHeartbeatRequest
{
    /// <summary>
    /// 许可证编号。
    /// </summary>
    public string LicenseKey { get; set; } = string.Empty;

    /// <summary>
    /// 当前服务器硬件指纹。
    /// </summary>
    public string HardwareFingerprint { get; set; } = string.Empty;

    /// <summary>
    /// 当前实例标识。
    /// </summary>
    public string InstanceId { get; set; } = string.Empty;

    /// <summary>
    /// 发送时间（UTC）。
    /// </summary>
    public DateTime SentAtUtc { get; set; }
}