using System.Management;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Modules.SystemManagement.Services;

/// <summary>
/// Windows 服务器硬件检测器。
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsServerHardwareDetector : IServerHardwareDetector
{
    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<WindowsServerHardwareDetector> _logger;

    /// <summary>
    /// 初始化检测器实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    public WindowsServerHardwareDetector(ILogger<WindowsServerHardwareDetector> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 采集当前服务器硬件快照。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>硬件快照。</returns>
    public Task<ServerHardwareSnapshot> CaptureHardwareStateAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(CaptureHardwareState, cancellationToken);
    }

    /// <summary>
    /// 校验硬件完整性。
    /// </summary>
    /// <param name="hardwareSnapshot">当前硬件快照。</param>
    /// <returns>完整性结果。</returns>
    public ServerHardwareIntegrityResult VerifyHardwareIntegrity(ServerHardwareSnapshot hardwareSnapshot)
    {
        ArgumentNullException.ThrowIfNull(hardwareSnapshot);

        ServerHardwareSnapshot snapshot = NormalizeSnapshot(hardwareSnapshot);
        snapshot.Fingerprint ??= ComputeServerFingerprint(snapshot);

        _logger.LogInformation("硬件完整性校验已完成，当前未启用基线比对，指纹: {Fingerprint}", snapshot.Fingerprint);

        return new ServerHardwareIntegrityResult
        {
            Status = HardwareStatusEnum.Intact,
            RiskLevel = HardwareRiskLevel.Safe,
            ChangedComponents = [],
            VerifiedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// 采集硬件状态。
    /// </summary>
    /// <returns>硬件快照。</returns>
    private ServerHardwareSnapshot CaptureHardwareState()
    {
        try
        {
            ServerHardwareSnapshot snapshot = new()
            {
                CpuInfo = NormalizeTextValue(GetCpuInfo()),
                MotherboardSerial = NormalizeIdentityValue(GetMotherboardSerial()),
                StorageDeviceSerial = NormalizeIdentityValue(GetStorageDeviceSerial()),
                NicMacAddress = NormalizeMacAddresses(GetNetworkMacAddresses()),
                OsVersionInfo = NormalizeTextValue(GetOsVersion()),
                SystemUuid = NormalizeIdentityValue(GetSystemUuid()),
                FirmwareVersion = NormalizeTextValue(GetFirmwareVersion()),
                CapturedAt = DateTime.UtcNow
            };
            snapshot.Fingerprint = ComputeServerFingerprint(snapshot);
            return snapshot;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "采集 Windows 服务器硬件状态失败。");
            throw;
        }
    }

    /// <summary>
    /// 获取 CPU 信息。
    /// </summary>
    /// <returns>CPU 信息。</returns>
    private string? GetCpuInfo()
    {
        return QuerySingleValue("SELECT Name FROM Win32_Processor", "Name");
    }

    /// <summary>
    /// 获取主板序列号。
    /// </summary>
    /// <returns>主板序列号。</returns>
    private string? GetMotherboardSerial()
    {
        return QuerySingleValue("SELECT SerialNumber FROM Win32_BaseBoard", "SerialNumber");
    }

    /// <summary>
    /// 获取磁盘序列号。
    /// </summary>
    /// <returns>磁盘序列号。</returns>
    private string? GetStorageDeviceSerial()
    {
        return QuerySingleValue("SELECT SerialNumber FROM Win32_PhysicalMedia", "SerialNumber");
    }

    /// <summary>
    /// 获取网卡地址。
    /// </summary>
    /// <returns>网卡地址集合。</returns>
    private string? GetNetworkMacAddresses()
    {
        try
        {
            List<string> macs = [];
            using ManagementObjectSearcher searcher =
                new("SELECT MACAddress FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled=true");
            foreach (ManagementObject item in searcher.Get())
            {
                string? mac = item["MACAddress"]?.ToString();
                if (!string.IsNullOrWhiteSpace(mac))
                {
                    macs.Add(mac);
                }
            }

            return macs.Count == 0 ? null : string.Join(',', macs);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取网卡地址失败。");
            return null;
        }
    }

    /// <summary>
    /// 获取操作系统版本。
    /// </summary>
    /// <returns>操作系统版本。</returns>
    private string? GetOsVersion()
    {
        return QuerySingleValue("SELECT Caption FROM Win32_OperatingSystem", "Caption");
    }

    /// <summary>
    /// 获取系统 UUID。
    /// </summary>
    /// <returns>系统 UUID。</returns>
    private string? GetSystemUuid()
    {
        return QuerySingleValue("SELECT UUID FROM Win32_ComputerSystemProduct", "UUID");
    }

    /// <summary>
    /// 获取固件版本。
    /// </summary>
    /// <returns>固件版本。</returns>
    private string? GetFirmwareVersion()
    {
        return QuerySingleValue("SELECT CurrentVersion FROM Win32_BIOS", "CurrentVersion");
    }

    /// <summary>
    /// 执行 WMI 单值查询。
    /// </summary>
    /// <param name="query">查询语句。</param>
    /// <param name="propertyName">字段名。</param>
    /// <returns>查询结果。</returns>
    private string? QuerySingleValue(string query, string propertyName)
    {
        try
        {
            using ManagementObjectSearcher searcher = new(query);
            foreach (ManagementObject item in searcher.Get())
            {
                string? value = item[propertyName]?.ToString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "执行硬件查询失败: {Query}", query);
        }

        return null;
    }

    /// <summary>
    /// 计算服务器硬件指纹。
    /// </summary>
    /// <param name="snapshot">硬件快照。</param>
    /// <returns>硬件指纹。</returns>
    private static string ComputeServerFingerprint(ServerHardwareSnapshot snapshot)
    {
        using SHA256 sha256 = SHA256.Create();
        byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(snapshot.GetCombinedHash()));
        return BitConverter.ToString(hashBytes, 0, 8).Replace("-", string.Empty, StringComparison.Ordinal).ToUpperInvariant();
    }

    /// <summary>
    /// 规范化快照内容。
    /// </summary>
    /// <param name="snapshot">原始快照。</param>
    /// <returns>规范化结果。</returns>
    private static ServerHardwareSnapshot NormalizeSnapshot(ServerHardwareSnapshot snapshot)
    {
        return new ServerHardwareSnapshot
        {
            Fingerprint = NormalizeIdentityValue(snapshot.Fingerprint),
            CpuInfo = NormalizeTextValue(snapshot.CpuInfo),
            MotherboardSerial = NormalizeIdentityValue(snapshot.MotherboardSerial),
            StorageDeviceSerial = NormalizeIdentityValue(snapshot.StorageDeviceSerial),
            NicMacAddress = NormalizeMacAddresses(snapshot.NicMacAddress),
            OsVersionInfo = NormalizeTextValue(snapshot.OsVersionInfo),
            SystemUuid = NormalizeIdentityValue(snapshot.SystemUuid),
            FirmwareVersion = NormalizeTextValue(snapshot.FirmwareVersion),
            CapturedAt = snapshot.CapturedAt == default ? DateTime.UtcNow : snapshot.CapturedAt
        };
    }

    /// <summary>
    /// 规范化标识值。
    /// </summary>
    /// <param name="value">原始值。</param>
    /// <returns>规范化结果。</returns>
    private static string? NormalizeIdentityValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string normalized = value.Trim().Replace("{", string.Empty).Replace("}", string.Empty);
        normalized = string.Concat(normalized.Where(character => !char.IsWhiteSpace(character)));
        return normalized.ToUpperInvariant();
    }

    /// <summary>
    /// 规范化普通文本。
    /// </summary>
    /// <param name="value">原始值。</param>
    /// <returns>规范化结果。</returns>
    private static string? NormalizeTextValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string[] segments = value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(' ', segments).Trim();
    }

    /// <summary>
    /// 规范化网卡地址集合。
    /// </summary>
    /// <param name="value">原始值。</param>
    /// <returns>规范化结果。</returns>
    private static string? NormalizeMacAddresses(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string[] macs = value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(item => item.Replace(":", "-").Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return macs.Length == 0 ? null : string.Join(',', macs);
    }
}



