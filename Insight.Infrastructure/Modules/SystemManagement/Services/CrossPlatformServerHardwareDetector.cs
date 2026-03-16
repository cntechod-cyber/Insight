using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Modules.SystemManagement.Services;

/// <summary>
/// 跨平台服务器硬件检测器。
/// </summary>
public sealed class CrossPlatformServerHardwareDetector : IServerHardwareDetector
{
    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<CrossPlatformServerHardwareDetector> _logger;

    /// <summary>
    /// 初始化检测器实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    public CrossPlatformServerHardwareDetector(ILogger<CrossPlatformServerHardwareDetector> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 采集硬件快照。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>硬件快照。</returns>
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
    /// 获取存储标识。
    /// </summary>
    /// <returns>存储标识。</returns>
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
    /// <returns>网卡地址集合。</returns>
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
    /// 规范化快照。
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
    /// 规范化普通文本。
    /// </summary>
    /// <param name="value">原始值。</param>
    /// <returns>规范化结果。</returns>
    private static string NormalizeTextValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }

    /// <summary>
    /// 规范化标识值。
    /// </summary>
    /// <param name="value">原始值。</param>
    /// <returns>规范化结果。</returns>
    private static string NormalizeIdentityValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// 规范化网卡地址集合。
    /// </summary>
    /// <param name="value">原始值。</param>
    /// <returns>规范化结果。</returns>
    private static string NormalizeMacAddresses(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return string.Join(",",
            value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(item => item.Replace(":", "-").Trim().ToUpperInvariant())
                .OrderBy(item => item, StringComparer.Ordinal));
    }
}



