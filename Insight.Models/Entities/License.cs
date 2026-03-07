using Insight.Models.Enums;

namespace Insight.Models.Entities;

/// <summary>
/// 授权实体。
/// </summary>
public class License : BaseEntity
{
    /// <summary>
    /// 授权密钥。
    /// </summary>
    public string LicenseKey { get; set; } = string.Empty;

    /// <summary>
    /// 绑定硬件指纹。
    /// </summary>
    public string? HardwareFingerprint { get; set; }

    /// <summary>
    /// 激活时间（UTC）。
    /// </summary>
    public DateTime? ActivatedAt { get; set; }

    /// <summary>
    /// 过期时间（UTC）。
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// 授权状态。
    /// </summary>
    public LicenseStatus Status { get; set; } = LicenseStatus.Pending;
}
