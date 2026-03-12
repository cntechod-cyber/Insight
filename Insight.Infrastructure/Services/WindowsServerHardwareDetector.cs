using System.Management;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Services;

/// <summary>
/// Windows 服务器硬件检测器实现，使用 WMI 采集硬件信息。
/// </summary>
[SupportedOSPlatform("windows")]
public class WindowsServerHardwareDetector : IServerHardwareDetector
{
    /// <summary>
    /// 日志记录器，用于输出硬件检测日志。
    /// </summary>
    private readonly ILogger<WindowsServerHardwareDetector> _logger;

    /// <summary>
    /// 初始化 Windows 服务器硬件检测器。
    /// </summary>
    /// <param name="logger">日志记录器</param>
    public WindowsServerHardwareDetector(ILogger<WindowsServerHardwareDetector> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 异步采集 Windows 服务器当前硬件状态快照。
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>当前硬件状态快照</returns>
    public async Task<ServerHardwareSnapshot> CaptureHardwareStateAsync(CancellationToken cancellationToken = default)
    {
        return await Task.Run(() => CaptureHardwareState(), cancellationToken);
    }

    /// <summary>
    /// 验证服务器硬件完整性（当前实现返回完好状态）。
    /// </summary>
    /// <param name="hardwareSnapshot">硬件状态快照</param>
    /// <returns>硬件完整性验证结果</returns>
    public ServerHardwareIntegrityResult VerifyHardwareIntegrity(ServerHardwareSnapshot hardwareSnapshot)
    {
        // 基础实现：计算当前快照的指纹
        var currentFingerprint = ComputeServerFingerprint(hardwareSnapshot);
        
        var result = new ServerHardwareIntegrityResult
        {
            Status = HardwareStatusEnum.Intact,
            RiskLevel = HardwareRiskLevel.Safe,
            AnomalyReason = null,
            ChangedComponents = [],
            VerifiedAt = DateTime.UtcNow
        };

        _logger.LogInformation("硬件完整性验证完成，状态: {Status}, 指纹: {Fingerprint}", 
            result.Status, currentFingerprint);

        return result;
    }

    /// <summary>
    /// 计算服务器硬件指纹（SHA256 哈希的 16 字符十六进制表示）。
    /// </summary>
    /// <param name="snapshot">硬件状态快照</param>
    /// <returns>16 字符硬件指纹</returns>
    private string ComputeServerFingerprint(ServerHardwareSnapshot snapshot)
    {
        var combinedHash = snapshot.GetCombinedHash();
        using (var sha256 = SHA256.Create())
        {
            var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(combinedHash));
            // 取前 8 字节（16 个十六进制字符）
            var fingerprint = BitConverter.ToString(hashBytes, 0, 8).Replace("-", "").ToUpperInvariant();
            return fingerprint;
        }
    }

    /// <summary>
    /// 采集硬件状态信息（同步实现）。
    /// </summary>
    private ServerHardwareSnapshot CaptureHardwareState()
    {
        try
        {
            var snapshot = new ServerHardwareSnapshot
            {
                CpuInfo = GetCpuInfo(),
                MotherboardSerial = GetMotherboardSerial(),
                StorageDeviceSerial = GetStorageDeviceSerial(),
                NicMacAddress = GetNetworkMacAddresses(),
                OsVersionInfo = GetOsVersion(),
                SystemUuid = GetSystemUuid(),
                FirmwareVersion = GetFirmwareVersion(),
                CapturedAt = DateTime.UtcNow
            };

            // 计算硬件指纹
            snapshot.Fingerprint = ComputeServerFingerprint(snapshot);

            _logger.LogInformation("硬件状态采集完成，指纹: {Fingerprint}", snapshot.Fingerprint);
            return snapshot;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "采集硬件状态失败");
            throw;
        }
    }

    /// <summary>
    /// 获取 CPU 信息。
    /// </summary>
    private string? GetCpuInfo()
    {
        try
        {
            using (var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor"))
            {
                foreach (var obj in searcher.Get())
                {
                    return obj["Name"]?.ToString();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取 CPU 信息失败");
        }
        return null;
    }

    /// <summary>
    /// 获取主板序列号。
    /// </summary>
    private string? GetMotherboardSerial()
    {
        try
        {
            using (var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BaseBoard"))
            {
                foreach (var obj in searcher.Get())
                {
                    return obj["SerialNumber"]?.ToString();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取主板序列号失败");
        }
        return null;
    }

    /// <summary>
    /// 获取存储设备序列号。
    /// </summary>
    private string? GetStorageDeviceSerial()
    {
        try
        {
            using (var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_PhysicalMedia"))
            {
                foreach (var obj in searcher.Get())
                {
                    var serial = obj["SerialNumber"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(serial))
                        return serial;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取存储设备序列号失败");
        }
        return null;
    }

    /// <summary>
    /// 获取网络适配器 MAC 地址。
    /// </summary>
    private string? GetNetworkMacAddresses()
    {
        try
        {
            var macs = new List<string>();
            using (var searcher = new ManagementObjectSearcher("SELECT MACAddress FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled=true"))
            {
                foreach (var obj in searcher.Get())
                {
                    var mac = obj["MACAddress"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(mac))
                        macs.Add(mac);
                }
            }
            return macs.Count > 0 ? string.Join(",", macs) : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取网络 MAC 地址失败");
        }
        return null;
    }

    /// <summary>
    /// 获取操作系统版本。
    /// </summary>
    private string? GetOsVersion()
    {
        try
        {
            using (var searcher = new ManagementObjectSearcher("SELECT Caption FROM Win32_OperatingSystem"))
            {
                foreach (var obj in searcher.Get())
                {
                    return obj["Caption"]?.ToString();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取操作系统版本失败");
        }
        return null;
    }

    /// <summary>
    /// 获取系统 UUID。
    /// </summary>
    private string? GetSystemUuid()
    {
        try
        {
            using (var searcher = new ManagementObjectSearcher("SELECT UUID FROM Win32_ComputerSystemProduct"))
            {
                foreach (var obj in searcher.Get())
                {
                    return obj["UUID"]?.ToString();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取系统 UUID 失败");
        }
        return null;
    }

    /// <summary>
    /// 获取固件版本。
    /// </summary>
    private string? GetFirmwareVersion()
    {
        try
        {
            using (var searcher = new ManagementObjectSearcher("SELECT CurrentVersion FROM Win32_BIOS"))
            {
                foreach (var obj in searcher.Get())
                {
                    return obj["CurrentVersion"]?.ToString();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取固件版本失败");
        }
        return null;
    }
}
