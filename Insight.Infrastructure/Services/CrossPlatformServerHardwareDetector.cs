using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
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
/// 跨平台服务器硬件检测器实现。
/// </summary>
public sealed class CrossPlatformServerHardwareDetector : IServerHardwareDetector
{
    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<CrossPlatformServerHardwareDetector> _logger;

    /// <summary>
    /// 服务器硬件基线存储。
    /// </summary>
    private readonly IServerHardwareBaselineStore? _baselineStore;

    /// <summary>
    /// 默认硬件完整性配置。
    /// </summary>
    private readonly HardwareIntegrityOptions _options;

    /// <summary>
    /// 硬件保护设置存储接口。
    /// </summary>
    private readonly IHardwareProtectionSettingsStore? _settingsStore;

    /// <summary>
    /// 初始化跨平台服务器硬件检测器。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="baselineStore">服务器硬件基线存储。</param>
    /// <param name="options">默认硬件完整性配置。</param>
    /// <param name="settingsStore">硬件保护设置存储接口。</param>
    public CrossPlatformServerHardwareDetector(
        ILogger<CrossPlatformServerHardwareDetector> logger,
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
    /// 采集当前服务器硬件状态快照。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>当前硬件状态快照。</returns>
    public Task<ServerHardwareSnapshot> CaptureHardwareStateAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ServerHardwareSnapshot snapshot = new()
        {
            CpuInfo = NormalizeTextValue($"{RuntimeInformation.ProcessArchitecture}/{Environment.ProcessorCount}"),
            MotherboardSerial = NormalizeIdentityValue(Environment.MachineName),
            StorageDeviceSerial = NormalizeIdentityValue(GetStorageIdentity()),
            NicMacAddress = NormalizeMacAddresses(GetNetworkMacAddresses()),
            OsVersionInfo = NormalizeTextValue(RuntimeInformation.OSDescription),
            SystemUuid = NormalizeIdentityValue($"{Environment.MachineName}-{RuntimeInformation.OSArchitecture}"),
            FirmwareVersion = NormalizeTextValue(RuntimeInformation.FrameworkDescription),
            CapturedAt = DateTime.UtcNow
        };
        snapshot.Fingerprint = ComputeServerFingerprint(snapshot);
        return Task.FromResult(snapshot);
    }

    /// <summary>
    /// 验证服务器硬件完整性。
    /// </summary>
    /// <param name="hardwareSnapshot">硬件状态快照。</param>
    /// <returns>硬件完整性验证结果。</returns>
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
                _logger.LogWarning("跨平台硬件基线不存在，已自动初始化，指纹: {Fingerprint}", hardwareSnapshot.Fingerprint);
                return new ServerHardwareIntegrityResult
                {
                    Status = HardwareStatusEnum.Intact,
                    RiskLevel = HardwareRiskLevel.Safe,
                    AnomalyReason = "服务器硬件基线已自动初始化。",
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
        TrackChange("HostIdentity", baselineSnapshot.MotherboardSerial, hardwareSnapshot.MotherboardSerial, criticalChanges);
        TrackChange("Storage", baselineSnapshot.StorageDeviceSerial, hardwareSnapshot.StorageDeviceSerial, criticalChanges);
        TrackChange("SystemUuid", baselineSnapshot.SystemUuid, hardwareSnapshot.SystemUuid, criticalChanges);
        TrackChange("Runtime", baselineSnapshot.FirmwareVersion, hardwareSnapshot.FirmwareVersion, mediumChanges);
        TrackChange("OperatingSystem", baselineSnapshot.OsVersionInfo, hardwareSnapshot.OsVersionInfo, mediumChanges);
        TrackChange("NetworkMac", baselineSnapshot.NicMacAddress, hardwareSnapshot.NicMacAddress, lowChanges);

        List<string> changedComponents = criticalChanges.Concat(mediumChanges).Concat(lowChanges).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return BuildIntegrityResult(changedComponents, criticalChanges, mediumChanges, lowChanges);
    }

    /// <summary>
    /// 获取存储标识信息。
    /// </summary>
    /// <returns>存储标识字符串。</returns>
    private static string GetStorageIdentity()
    {
        return string.Join(",",
            DriveInfo.GetDrives()
                .Where(drive => drive.IsReady)
                .Select(drive => $"{drive.Name}:{drive.DriveFormat}:{drive.TotalSize}"));
    }

    /// <summary>
    /// 获取网卡地址集合。
    /// </summary>
    /// <returns>排序后的 MAC 地址列表。</returns>
    private static string GetNetworkMacAddresses()
    {
        return string.Join(",",
            NetworkInterface.GetAllNetworkInterfaces()
                .Where(item => item.OperationalStatus == OperationalStatus.Up)
                .Select(item => item.GetPhysicalAddress().ToString())
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .OrderBy(item => item, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 规范化硬件快照。
    /// </summary>
    /// <param name="snapshot">硬件快照。</param>
    /// <returns>规范化后的快照。</returns>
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
            CapturedAt = snapshot.CapturedAt
        };
    }

    /// <summary>
    /// 构建完整性验证结果。
    /// </summary>
    /// <param name="changedComponents">所有变化组件。</param>
    /// <param name="criticalChanges">关键变化组件。</param>
    /// <param name="mediumChanges">中风险变化组件。</param>
    /// <param name="lowChanges">低风险变化组件。</param>
    /// <returns>完整性验证结果。</returns>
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
                AnomalyReason = $"检测到多个关键硬件组件发生变化: {string.Join(", ", criticalChanges)}",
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
                AnomalyReason = $"检测到关键硬件组件发生变化: {criticalChanges[0]}",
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
                AnomalyReason = $"检测到环境级变化: {string.Join(", ", mediumChanges)}",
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
                AnomalyReason = $"检测到低风险变化: {string.Join(", ", lowChanges)}",
                ChangedComponents = changedComponents,
                VerifiedAt = DateTime.UtcNow
            };
        }

        return new ServerHardwareIntegrityResult
        {
            Status = HardwareStatusEnum.Intact,
            RiskLevel = HardwareRiskLevel.Safe,
            ChangedComponents = changedComponents,
            VerifiedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// 跟踪指定组件是否发生变化。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <param name="baselineValue">基线值。</param>
    /// <param name="currentValue">当前值。</param>
    /// <param name="targetCollection">变化集合。</param>
    private static void TrackChange(string componentName, string? baselineValue, string? currentValue, ICollection<string> targetCollection)
    {
        if (!string.Equals(baselineValue, currentValue, StringComparison.OrdinalIgnoreCase))
        {
            targetCollection.Add(componentName);
        }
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
    /// 规范化普通文本值。
    /// </summary>
    /// <param name="value">原始值。</param>
    /// <returns>规范化后的值。</returns>
    private static string NormalizeTextValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }

    /// <summary>
    /// 规范化标识值。
    /// </summary>
    /// <param name="value">原始值。</param>
    /// <returns>规范化后的值。</returns>
    private static string NormalizeIdentityValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// 规范化 MAC 地址集合。
    /// </summary>
    /// <param name="value">原始值。</param>
    /// <returns>规范化后的 MAC 地址集合。</returns>
    private static string NormalizeMacAddresses(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return string.Join(",",
            value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(item => item.ToUpperInvariant())
                .OrderBy(item => item, StringComparer.Ordinal));
    }

    /// <summary>
    /// 判断是否应自动初始化硬件基线。
    /// </summary>
    /// <returns>是否自动初始化。</returns>
    private bool ShouldAutoInitializeBaseline()
    {
        return _settingsStore?.GetCurrent().AutoInitializeHardwareBaseline ?? _options.AutoInitializeBaseline;
    }
}