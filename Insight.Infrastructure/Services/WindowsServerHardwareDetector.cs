using System.Management;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Infrastructure.Interfaces;
using Insight.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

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
    /// 服务器硬件基线存储。
    /// </summary>
    private readonly IServerHardwareBaselineStore? _baselineStore;

    /// <summary>
    /// 硬件完整性配置项。
    /// </summary>
    private readonly HardwareIntegrityOptions _options;

    /// <summary>
    /// 硬件保护设置存储接口。
    /// </summary>
    private readonly IHardwareProtectionSettingsStore? _settingsStore;

    /// <summary>
    /// 初始化 Windows 服务器硬件检测器。
    /// </summary>
    /// <param name="logger">日志记录器</param>
    /// <param name="baselineStore">服务器硬件基线存储。</param>
    /// <param name="options">硬件完整性配置项。</param>
    public WindowsServerHardwareDetector(
        ILogger<WindowsServerHardwareDetector> logger,
        IServerHardwareBaselineStore? baselineStore = null,
        IOptions<HardwareIntegrityOptions>? options = null,
        IHardwareProtectionSettingsStore? settingsStore = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _baselineStore = baselineStore;
        _options = options?.Value ?? new HardwareIntegrityOptions();
        _settingsStore = settingsStore;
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
    /// 验证服务器硬件完整性。
    /// </summary>
    /// <param name="hardwareSnapshot">硬件状态快照</param>
    /// <returns>硬件完整性验证结果</returns>
    public ServerHardwareIntegrityResult VerifyHardwareIntegrity(ServerHardwareSnapshot hardwareSnapshot)
    {
        ArgumentNullException.ThrowIfNull(hardwareSnapshot);

        hardwareSnapshot = NormalizeSnapshot(hardwareSnapshot);
        hardwareSnapshot.Fingerprint ??= ComputeServerFingerprint(hardwareSnapshot);
        ServerHardwareSnapshot? baselineSnapshot = _baselineStore?.LoadBaseline();
        if (baselineSnapshot == null)
        {
            if (_baselineStore != null && ShouldAutoInitializeBaseline())
            {
                _baselineStore.SaveBaseline(hardwareSnapshot);
                _logger.LogWarning("服务器硬件基线不存在，已使用当前快照自动初始化，指纹: {Fingerprint}", hardwareSnapshot.Fingerprint);
                return new ServerHardwareIntegrityResult
                {
                    Status = HardwareStatusEnum.Intact,
                    RiskLevel = HardwareRiskLevel.Safe,
                    AnomalyReason = "服务器硬件基线已自动初始化。",
                    ChangedComponents = [],
                    VerifiedAt = DateTime.UtcNow
                };
            }

            throw new InvalidOperationException("服务器硬件基线不存在，无法执行完整性校验。");
        }

        baselineSnapshot = NormalizeSnapshot(baselineSnapshot);
        baselineSnapshot.Fingerprint ??= ComputeServerFingerprint(baselineSnapshot);

        List<string> criticalChanges = [];
        List<string> mediumChanges = [];
        List<string> lowChanges = [];

        TrackChange("CPU", baselineSnapshot.CpuInfo, hardwareSnapshot.CpuInfo, criticalChanges);
        TrackChange("Motherboard", baselineSnapshot.MotherboardSerial, hardwareSnapshot.MotherboardSerial, criticalChanges);
        TrackChange("Storage", baselineSnapshot.StorageDeviceSerial, hardwareSnapshot.StorageDeviceSerial, criticalChanges);
        TrackChange("SystemUuid", baselineSnapshot.SystemUuid, hardwareSnapshot.SystemUuid, criticalChanges);
        TrackChange("Firmware", baselineSnapshot.FirmwareVersion, hardwareSnapshot.FirmwareVersion, mediumChanges);
        TrackChange("OperatingSystem", baselineSnapshot.OsVersionInfo, hardwareSnapshot.OsVersionInfo, mediumChanges);
        TrackChange("NetworkMac", baselineSnapshot.NicMacAddress, hardwareSnapshot.NicMacAddress, lowChanges);

        List<string> changedComponents = criticalChanges
            .Concat(mediumChanges)
            .Concat(lowChanges)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        ServerHardwareIntegrityResult result = BuildIntegrityResult(changedComponents, criticalChanges, mediumChanges, lowChanges);
        _logger.LogInformation(
            "硬件完整性验证完成，状态: {Status}, 风险: {RiskLevel}, 指纹: {Fingerprint}, 变化部件: {Components}",
            result.Status,
            result.RiskLevel,
            hardwareSnapshot.Fingerprint,
            changedComponents.Count == 0 ? "none" : string.Join(",", changedComponents));

        return result;
    }

    /// <summary>
    /// 判断是否应自动初始化硬件基线。
    /// </summary>
    /// <returns>是否自动初始化。</returns>
    private bool ShouldAutoInitializeBaseline()
    {
        return _settingsStore?.GetCurrent().AutoInitializeHardwareBaseline ?? _options.AutoInitializeBaseline;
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
                CpuInfo = NormalizeTextValue(GetCpuInfo()),
                MotherboardSerial = NormalizeIdentityValue(GetMotherboardSerial()),
                StorageDeviceSerial = NormalizeIdentityValue(GetStorageDeviceSerial()),
                NicMacAddress = NormalizeMacAddresses(GetNetworkMacAddresses()),
                OsVersionInfo = NormalizeTextValue(GetOsVersion()),
                SystemUuid = NormalizeIdentityValue(GetSystemUuid()),
                FirmwareVersion = NormalizeTextValue(GetFirmwareVersion()),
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
                    {
                        return serial;
                    }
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
                    {
                        macs.Add(mac);
                    }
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

    /// <summary>
    /// 归一化硬件快照，用于稳定比较。
    /// </summary>
    /// <param name="snapshot">原始硬件快照。</param>
    /// <returns>归一化后的硬件快照。</returns>
    private ServerHardwareSnapshot NormalizeSnapshot(ServerHardwareSnapshot snapshot)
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
    /// 记录组件变化。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <param name="baselineValue">基线值。</param>
    /// <param name="currentValue">当前值。</param>
    /// <param name="target">变化集合。</param>
    private static void TrackChange(string componentName, string? baselineValue, string? currentValue, ICollection<string> target)
    {
        if (!string.Equals(baselineValue, currentValue, StringComparison.OrdinalIgnoreCase))
        {
            target.Add(componentName);
        }
    }

    /// <summary>
    /// 根据变化组件构造完整性校验结果。
    /// </summary>
    /// <param name="changedComponents">全部变化组件。</param>
    /// <param name="criticalChanges">关键变化组件。</param>
    /// <param name="mediumChanges">中风险变化组件。</param>
    /// <param name="lowChanges">低风险变化组件。</param>
    /// <returns>完整性校验结果。</returns>
    private static ServerHardwareIntegrityResult BuildIntegrityResult(
        List<string> changedComponents,
        List<string> criticalChanges,
        List<string> mediumChanges,
        List<string> lowChanges)
    {
        if (criticalChanges.Count >= 2)
        {
            return new ServerHardwareIntegrityResult
            {
                Status = HardwareStatusEnum.Critical,
                RiskLevel = HardwareRiskLevel.Critical,
                AnomalyReason = $"检测到多个关键硬件组件发生变化：{string.Join(", ", criticalChanges)}。",
                ChangedComponents = changedComponents,
                VerifiedAt = DateTime.UtcNow
            };
        }

        if (criticalChanges.Count == 1)
        {
            return new ServerHardwareIntegrityResult
            {
                Status = HardwareStatusEnum.Compromised,
                RiskLevel = HardwareRiskLevel.High,
                AnomalyReason = $"检测到关键硬件组件发生变化：{criticalChanges[0]}。",
                ChangedComponents = changedComponents,
                VerifiedAt = DateTime.UtcNow
            };
        }

        if (mediumChanges.Count > 0)
        {
            return new ServerHardwareIntegrityResult
            {
                Status = HardwareStatusEnum.Intact,
                RiskLevel = HardwareRiskLevel.Medium,
                AnomalyReason = $"检测到环境级变化：{string.Join(", ", mediumChanges.Concat(lowChanges).Distinct(StringComparer.OrdinalIgnoreCase))}。",
                ChangedComponents = changedComponents,
                VerifiedAt = DateTime.UtcNow
            };
        }

        if (lowChanges.Count > 0)
        {
            return new ServerHardwareIntegrityResult
            {
                Status = HardwareStatusEnum.Intact,
                RiskLevel = HardwareRiskLevel.Low,
                AnomalyReason = $"检测到低风险变化：{string.Join(", ", lowChanges)}。",
                ChangedComponents = changedComponents,
                VerifiedAt = DateTime.UtcNow
            };
        }

        return new ServerHardwareIntegrityResult
        {
            Status = HardwareStatusEnum.Intact,
            RiskLevel = HardwareRiskLevel.Safe,
            AnomalyReason = null,
            ChangedComponents = [],
            VerifiedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// 归一化硬件标识类字符串。
    /// </summary>
    /// <param name="value">原始字符串。</param>
    /// <returns>归一化结果。</returns>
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
    /// 归一化普通文本值。
    /// </summary>
    /// <param name="value">原始字符串。</param>
    /// <returns>归一化结果。</returns>
    private static string? NormalizeTextValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string[] segments = value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(' ', segments).Trim();
    }

    /// <summary>
    /// 归一化 MAC 地址集合。
    /// </summary>
    /// <param name="value">原始 MAC 地址字符串。</param>
    /// <returns>归一化结果。</returns>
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
