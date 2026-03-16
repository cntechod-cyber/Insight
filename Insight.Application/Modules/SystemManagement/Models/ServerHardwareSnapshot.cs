namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 服务器硬件状态快照，记录特定时间点的服务器硬件信息。
/// </summary>
public class ServerHardwareSnapshot
{
    /// <summary>
    /// 获取或设置服务器硬件指纹（SHA256 哈希的 16 字符十六进制表示），例如 "A1B2C3D4E5F60718"。
    /// </summary>
    public string? Fingerprint { get; set; }

    /// <summary>
    /// 获取或设置 CPU 信息，例如 "Intel Core i7-9700K"。
    /// </summary>
    public string? CpuInfo { get; set; }

    /// <summary>
    /// 获取或设置主板序列号，用于唯一标识主板。
    /// </summary>
    public string? MotherboardSerial { get; set; }

    /// <summary>
    /// 获取或设置存储设备序列号（如硬盘或 SSD），用于识别存储硬件。
    /// </summary>
    public string? StorageDeviceSerial { get; set; }

    /// <summary>
    /// 获取或设置网络适配器 MAC 地址，逗号分隔。
    /// </summary>
    public string? NicMacAddress { get; set; }

    /// <summary>
    /// 获取或设置操作系统版本信息，例如 "Windows Server 2022"。
    /// </summary>
    public string? OsVersionInfo { get; set; }

    /// <summary>
    /// 获取或设置系统 UUID，唯一标识系统硬件配置。
    /// </summary>
    public string? SystemUuid { get; set; }

    /// <summary>
    /// 获取或设置固件版本（BIOS/UEFI）信息。
    /// </summary>
    public string? FirmwareVersion { get; set; }

    /// <summary>
    /// 获取或设置快照采集的时间戳（UTC）。
    /// </summary>
    public DateTime CapturedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// 返回服务器硬件状态的字符串表示，用于日志和显示。
    /// </summary>
    /// <returns>硬件状态摘要</returns>
    public override string ToString()
    {
        return $"Fingerprint: {Fingerprint}, CPU: {CpuInfo}, Motherboard: {MotherboardSerial}, Storage: {StorageDeviceSerial}";
    }

    /// <summary>
    /// 计算此快照中所有硬件组件信息的组合哈希，用于完整性比对。
    /// </summary>
    /// <returns>包含所有硬件信息的组合字符串</returns>
    public string GetCombinedHash()
    {
        return string.Concat(
            CpuInfo ?? string.Empty,
            MotherboardSerial ?? string.Empty,
            StorageDeviceSerial ?? string.Empty,
            NicMacAddress ?? string.Empty,
            OsVersionInfo ?? string.Empty,
            SystemUuid ?? string.Empty,
            FirmwareVersion ?? string.Empty
        );
    }
}


