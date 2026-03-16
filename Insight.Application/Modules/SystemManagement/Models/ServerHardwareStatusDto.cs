namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 服务器硬件状态数据传输对象。
/// </summary>
public class ServerHardwareStatusDto
{
    /// <summary>
    /// 硬件状态（Intact/Compromised/Critical）。
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// 硬件指纹（6位十六进制，如 "A1B2C3"）。
    /// </summary>
    public string HardwareFingerprint { get; set; } = string.Empty;

    /// <summary>
    /// CPU 信息。
    /// </summary>
    public string CpuInfo { get; set; } = string.Empty;

    /// <summary>
    /// 主板序列号。
    /// </summary>
    public string MotherboardSerial { get; set; } = string.Empty;

    /// <summary>
    /// 主硬盘序列号。
    /// </summary>
    public string StorageDeviceSerial { get; set; } = string.Empty;

    /// <summary>
    /// 主网卡 MAC 地址。
    /// </summary>
    public string NicMacAddress { get; set; } = string.Empty;

    /// <summary>
    /// 操作系统版本。
    /// </summary>
    public string OsVersionInfo { get; set; } = string.Empty;

    /// <summary>
    /// 系统 UUID。
    /// </summary>
    public string SystemUuid { get; set; } = string.Empty;

    /// <summary>
    /// 固件版本。
    /// </summary>
    public string FirmwareVersion { get; set; } = string.Empty;

    /// <summary>
    /// 采集时间（UTC）。
    /// </summary>
    public DateTime CapturedAt { get; set; }

    /// <summary>
    /// 风险等级（Safe/Low/Medium/High/Critical）。
    /// </summary>
    public string RiskLevel { get; set; } = string.Empty;

    /// <summary>
    /// 硬件是否完整（无异常）。
    /// </summary>
    public bool IsHealthy { get; set; }
}


