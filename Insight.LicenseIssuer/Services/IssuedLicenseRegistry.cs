using System.Text.Json;
using Insight.LicenseIssuer.Models;
using Insight.LicenseIssuer.Options;
using Microsoft.Extensions.Options;

namespace Insight.LicenseIssuer.Services;

/// <summary>
/// 已签发许可证注册表。
/// </summary>
public sealed class IssuedLicenseRegistry
{
    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly object _syncRoot = new();
    private readonly string _registryFilePath;

    /// <summary>
    /// 初始化注册表。
    /// </summary>
    /// <param name="options">存储配置。</param>
    public IssuedLicenseRegistry(IOptions<IssuerStorageOptions> options)
    {
        IssuerStorageOptions resolved = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _registryFilePath = Path.GetFullPath(resolved.RegistryFilePath);
    }

    /// <summary>
    /// 保存签发记录。
    /// </summary>
    /// <param name="record">许可证记录。</param>
    public void Save(IssuedLicenseRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        lock (_syncRoot)
        {
            List<IssuedLicenseRecord> records = LoadAllInternal();
            int index = records.FindIndex(x => string.Equals(x.LicenseKey, record.LicenseKey, StringComparison.Ordinal));
            if (index >= 0)
            {
                records[index] = record;
            }
            else
            {
                records.Add(record);
            }

            PersistInternal(records);
        }
    }

    /// <summary>
    /// 根据许可证编号查找记录。
    /// </summary>
    /// <param name="licenseKey">许可证编号。</param>
    /// <returns>许可证记录。</returns>
    public IssuedLicenseRecord? Find(string licenseKey)
    {
        lock (_syncRoot)
        {
            return LoadAllInternal().FirstOrDefault(x => string.Equals(x.LicenseKey, licenseKey, StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// 更新已绑定的硬件指纹。
    /// </summary>
    /// <param name="licenseKey">许可证编号。</param>
    /// <param name="hardwareFingerprint">硬件指纹。</param>
    /// <returns>更新后的记录。</returns>
    public IssuedLicenseRecord? BindHardwareFingerprint(string licenseKey, string hardwareFingerprint)
    {
        lock (_syncRoot)
        {
            List<IssuedLicenseRecord> records = LoadAllInternal();
            int index = records.FindIndex(x => string.Equals(x.LicenseKey, licenseKey, StringComparison.Ordinal));
            if (index < 0)
            {
                return null;
            }

            records[index].BoundHardwareFingerprint = hardwareFingerprint;
            PersistInternal(records);
            return records[index];
        }
    }

    private List<IssuedLicenseRecord> LoadAllInternal()
    {
        if (!File.Exists(_registryFilePath))
        {
            return [];
        }

        string json = File.ReadAllText(_registryFilePath);
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<IssuedLicenseRecord>>(json, JsonSerializerOptions) ?? [];
    }

    private void PersistInternal(List<IssuedLicenseRecord> records)
    {
        string? directory = Path.GetDirectoryName(_registryFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(_registryFilePath, JsonSerializer.Serialize(records, JsonSerializerOptions));
    }
}