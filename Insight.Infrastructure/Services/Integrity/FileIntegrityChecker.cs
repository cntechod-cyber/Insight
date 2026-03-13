using Insight.Application.Interfaces;
using Insight.Application.Models.Integrity;
using Insight.Infrastructure.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text.Json;

namespace Insight.Infrastructure.Services.Integrity;

/// <summary>
/// 文件完整性基线检查器实现。
/// </summary>
public sealed class FileIntegrityChecker : IFileIntegrityChecker
{
    /// <summary>
    /// 宿主环境信息。
    /// </summary>
    private readonly IHostEnvironment _environment;
    /// <summary>
    /// 完整性检查配置。
    /// </summary>
    private readonly FileIntegrityBaselineOptions _options;

    /// <summary>
    /// 硬件保护设置存储接口。
    /// </summary>
    private readonly IHardwareProtectionSettingsStore? _settingsStore;

    /// <summary>
    /// 初始化文件完整性检查器。
    /// </summary>
    /// <param name="environment">宿主环境</param>
    /// <param name="options">完整性检查配置</param>
    public FileIntegrityChecker(
        IHostEnvironment environment,
        IOptions<FileIntegrityBaselineOptions> options,
        IHardwareProtectionSettingsStore? settingsStore = null)
    {
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _settingsStore = settingsStore;
    }

    /// <summary>
    /// 执行基线文件完整性检查。
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>检查结果；当配置禁用时直接返回通过结果</returns>
    public async Task<FileIntegrityCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        bool enabled = _settingsStore?.GetCurrent().FileIntegrityEnabled ?? _options.Enabled;
        string configuredBaselinePath = _settingsStore?.GetCurrent().FileIntegrityBaselineFilePath ?? _options.BaselineFilePath;
        int maxReportedIssues = _settingsStore?.GetCurrent().FileIntegrityMaxReportedIssues ?? _options.MaxReportedIssues;

        if (!enabled)
        {
            return FileIntegrityCheckResult.Valid();
        }

        string contentRootPath = Path.GetFullPath(_environment.ContentRootPath);
        string baselinePath = ResolveBaselinePath(contentRootPath, configuredBaselinePath);
        List<FileIntegrityIssue> issues = new();

        if (!File.Exists(baselinePath))
        {
            issues.Add(new FileIntegrityIssue(configuredBaselinePath, "baseline file is missing"));
            return FileIntegrityCheckResult.Invalid(issues);
        }

        FileIntegrityBaselineDocument? baseline = await ReadBaselineAsync(baselinePath, cancellationToken);
        if (baseline == null || baseline.Files.Count == 0)
        {
            issues.Add(new FileIntegrityIssue(configuredBaselinePath, "baseline content is invalid"));
            return FileIntegrityCheckResult.Invalid(issues);
        }

        foreach (FileIntegrityBaselineEntry entry in baseline.Files)
        {
            if (issues.Count >= maxReportedIssues)
            {
                break;
            }

            if (string.IsNullOrWhiteSpace(entry.Path) || string.IsNullOrWhiteSpace(entry.Sha256))
            {
                issues.Add(new FileIntegrityIssue(configuredBaselinePath, "baseline entry is invalid"));
                continue;
            }

            string fullPath = Path.GetFullPath(Path.Combine(contentRootPath, entry.Path));
            if (!fullPath.StartsWith(contentRootPath, StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(new FileIntegrityIssue(entry.Path, "path escapes content root"));
                continue;
            }

            if (!File.Exists(fullPath))
            {
                issues.Add(new FileIntegrityIssue(entry.Path, "file is missing"));
                continue;
            }

            string currentHash = await ComputeSha256Async(fullPath, cancellationToken);
            if (!string.Equals(currentHash, entry.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(new FileIntegrityIssue(entry.Path, "sha256 mismatch"));
            }
        }

        return issues.Count == 0
            ? FileIntegrityCheckResult.Valid()
            : FileIntegrityCheckResult.Invalid(issues);
    }

    private static async Task<FileIntegrityBaselineDocument?> ReadBaselineAsync(string baselinePath, CancellationToken cancellationToken)
    {
        await using FileStream stream = File.OpenRead(baselinePath);
        return await JsonSerializer.DeserializeAsync<FileIntegrityBaselineDocument>(stream, cancellationToken: cancellationToken);
    }

    private static string ResolveBaselinePath(string contentRootPath, string baselinePath)
    {
        if (Path.IsPathRooted(baselinePath))
        {
            return baselinePath;
        }

        return Path.Combine(contentRootPath, baselinePath);
    }

    private static async Task<string> ComputeSha256Async(string filePath, CancellationToken cancellationToken)
    {
        await using FileStream stream = File.OpenRead(filePath);
        using SHA256 sha256 = SHA256.Create();
        byte[] hash = await sha256.ComputeHashAsync(stream, cancellationToken);
        return Convert.ToHexString(hash);
    }
}
