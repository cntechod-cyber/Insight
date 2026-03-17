namespace Insight.Models.Entities;

/// <summary>
/// 硬件画像实体。
/// </summary>
public class HardwareProfile : BaseEntity
{
    /// <summary>
    /// 硬件指纹。
    /// </summary>
    public string Fingerprint { get; set; } = string.Empty;

    /// <summary>
    /// 设备名称。
    /// </summary>
    public string MachineName { get; set; } = string.Empty;

    /// <summary>
    /// 最近访问时间（UTC）。
    /// </summary>
    public DateTime LastSeenAtUtc { get; set; }
}
