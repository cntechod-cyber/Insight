using System.Text.Json;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Infrastructure.Interfaces;
using Insight.Infrastructure.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Services.Security;

/// <summary>
/// 基于文件系统的服务器硬件基线存储实现。
/// </summary>
public sealed class FileSystemServerHardwareBaselineStore : IServerHardwareBaselineStore
{
    /// <summary>
    /// JSON 序列化配置。
    /// </summary>
    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// 硬件完整性配置项。
    /// </summary>
    private readonly HardwareIntegrityOptions _options;

    /// <summary>
    /// 主机环境，用于解析相对路径。
    /// </summary>
    private readonly IHostEnvironment _hostEnvironment;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<FileSystemServerHardwareBaselineStore> _logger;

    /// <summary>
    /// 硬件保护设置存储接口。
    /// </summary>
    private readonly IHardwareProtectionSettingsStore? _settingsStore;

    /// <summary>
    /// 初始化文件系统硬件基线存储实例。
    /// </summary>
    /// <param name="options">硬件完整性配置项。</param>
    /// <param name="hostEnvironment">主机环境。</param>
    /// <param name="logger">日志记录器。</param>
    public FileSystemServerHardwareBaselineStore(
        IOptions<HardwareIntegrityOptions> options,
        IHostEnvironment hostEnvironment,
        ILogger<FileSystemServerHardwareBaselineStore> logger,
        IHardwareProtectionSettingsStore? settingsStore = null)
    {
        _options = options?.Value ?? new HardwareIntegrityOptions();
        _hostEnvironment = hostEnvironment ?? throw new ArgumentNullException(nameof(hostEnvironment));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _settingsStore = settingsStore;
    }

    /// <summary>
    /// 加载当前服务器硬件基线快照。
    /// </summary>
    /// <returns>硬件基线快照；若尚未初始化则返回空。</returns>
    public ServerHardwareSnapshot? LoadBaseline()
    {
        string path = ResolvePath();
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            string json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonSerializer.Deserialize<ServerHardwareSnapshot>(json, JsonSerializerOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载服务器硬件基线失败，路径: {Path}", path);
            throw new InvalidOperationException("服务器硬件基线文件读取失败。", ex);
        }
    }

    /// <summary>
    /// 保存服务器硬件基线快照。
    /// </summary>
    /// <param name="snapshot">要保存的硬件基线快照。</param>
    public void SaveBaseline(ServerHardwareSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        string path = ResolvePath();
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string json = JsonSerializer.Serialize(snapshot, JsonSerializerOptions);
        File.WriteAllText(path, json);
        _logger.LogInformation("服务器硬件基线已保存，路径: {Path}", path);
    }

    /// <summary>
    /// 解析硬件基线文件绝对路径。
    /// </summary>
    /// <returns>绝对路径。</returns>
    private string ResolvePath()
    {
        string baselineFilePath = _settingsStore?.GetCurrent().HardwareBaselineFilePath ?? _options.BaselineFilePath;
        if (Path.IsPathRooted(baselineFilePath))
        {
            return baselineFilePath;
        }

        return Path.Combine(_hostEnvironment.ContentRootPath, baselineFilePath);
    }
}