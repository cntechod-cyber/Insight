namespace Insight.Application.Models;

/// <summary>
/// 外部许可证授权心跳响应。
/// </summary>
public sealed class ExternalLicenseHeartbeatResponse
{
    /// <summary>
    /// 是否授权通过。
    /// </summary>
    public bool Authorized { get; set; }

    /// <summary>
    /// 当前外部状态。
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// 说明信息。
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// 外部服务记录的硬件指纹。
    /// </summary>
    public string BoundHardwareFingerprint { get; set; } = string.Empty;

    /// <summary>
    /// 检查时间（UTC）。
    /// </summary>
    public DateTime CheckedAtUtc { get; set; }

    /// <summary>
    /// 许可证到期时间（UTC）。
    /// </summary>
    public DateTime? ExpiresAtUtc { get; set; }
}