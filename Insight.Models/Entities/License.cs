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
    /// 绑定的服务器硬件指纹。
    /// 许可证绑定到特定服务器的硬件指纹，防止许可证被转移到其他服务器使用。
    /// </summary>
    public string? ServerHardwareFingerprint { get; set; }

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

    /// <summary>
    /// 服务器硬件最后一次验证通过的时间。
    /// 用于检测服务器硬件是否被破坏或入侵。
    /// </summary>
    public DateTime? ServerHardwareVerifiedAt { get; set; }
}
