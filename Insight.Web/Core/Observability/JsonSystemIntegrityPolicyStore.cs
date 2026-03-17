using System.Text.Json;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Microsoft.Extensions.Options;

namespace Insight.Web.Core.Observability;

/// <summary>
/// 基于 JSON 文件的系统完整性策略存储。
/// </summary>
public sealed class JsonSystemIntegrityPolicyStore : ISystemIntegrityPolicyStore
{
    /// <summary>
    /// JSON 序列化选项。
    /// </summary>
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    /// <summary>
    /// 同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

    /// <summary>
    /// 策略文件路径。
    /// </summary>
    private readonly string _filePath;

    /// <summary>
    /// 当前策略快照。
    /// </summary>
    private SystemIntegrityPolicySnapshot _currentSnapshot;

    /// <summary>
    /// 完整性策略审计存储接口。
    /// </summary>
    private readonly ISystemIntegrityPolicyAuditStore _auditStore;

    /// <summary>
    /// 初始化 JSON 策略存储实例。
    /// </summary>
    /// <param name="options">系统完整性配置选项。</param>
    /// <param name="hostEnvironment">宿主环境。</param>
    public JsonSystemIntegrityPolicyStore(IOptions<SystemIntegrityOptions> options, IHostEnvironment hostEnvironment, ISystemIntegrityPolicyAuditStore auditStore)
    {
        SystemIntegrityOptions resolvedOptions = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _filePath = ResolveFilePath(resolvedOptions.PolicyStoragePath, hostEnvironment?.ContentRootPath ?? throw new ArgumentNullException(nameof(hostEnvironment)));
        _auditStore = auditStore ?? throw new ArgumentNullException(nameof(auditStore));
        _currentSnapshot = LoadOrCreateDefaultSnapshot(resolvedOptions);
    }

    /// <summary>
    /// 获取当前系统完整性策略快照。
    /// </summary>
    /// <returns>系统完整性策略快照。</returns>
    public SystemIntegrityPolicySnapshot GetCurrent()
    {
        lock (_syncRoot)
        {
            return _currentSnapshot;
        }
    }

    /// <summary>
    /// 保存系统完整性策略快照。
    /// </summary>
    /// <param name="snapshot">策略快照。</param>
    public void Save(SystemIntegrityPolicySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        lock (_syncRoot)
        {
            string directoryPath = Path.GetDirectoryName(_filePath) ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            string json = JsonSerializer.Serialize(snapshot, SerializerOptions);
            File.WriteAllText(_filePath, json);
            _auditStore.Record(new SystemIntegrityPolicyAuditEntry(
                snapshot.UpdatedAtUtc,
                snapshot.UpdatedBy,
                BuildSummary(_currentSnapshot, snapshot)));
            _currentSnapshot = snapshot;
        }
    }

    /// <summary>
    /// 加载或创建默认策略快照。
    /// </summary>
    /// <param name="options">系统完整性配置选项。</param>
    /// <returns>系统完整性策略快照。</returns>
    private SystemIntegrityPolicySnapshot LoadOrCreateDefaultSnapshot(SystemIntegrityOptions options)
    {
        if (File.Exists(_filePath))
        {
            string json = File.ReadAllText(_filePath);
            SystemIntegrityPolicySnapshot? snapshot = JsonSerializer.Deserialize<SystemIntegrityPolicySnapshot>(json, SerializerOptions);
            if (snapshot != null)
            {
                return snapshot;
            }
        }

        return new SystemIntegrityPolicySnapshot(
            options.AllowedConfigurationChanges,
            options.AllowedFileChanges,
            options.AllowedTableChanges,
            options.MaintenanceWindows
                .Select(item => new SystemIntegrityMaintenanceWindow(item.StartUtc, item.EndUtc, item.Reason, item.AllowedTargets))
                .ToArray(),
            DateTime.UtcNow,
            "appsettings");
    }

    /// <summary>
    /// 解析策略文件路径。
    /// </summary>
    /// <param name="path">原始路径。</param>
    /// <param name="contentRootPath">内容根目录。</param>
    /// <returns>绝对路径。</returns>
    private static string ResolveFilePath(string path, string contentRootPath)
    {
        return Path.IsPathRooted(path)
            ? path
            : Path.Combine(contentRootPath, path);
    }

    /// <summary>
    /// 构建策略变更摘要。
    /// </summary>
    /// <param name="before">变更前快照。</param>
    /// <param name="after">变更后快照。</param>
    /// <returns>变更摘要。</returns>
    private static string BuildSummary(SystemIntegrityPolicySnapshot before, SystemIntegrityPolicySnapshot after)
    {
        int configCount = after.AllowedConfigurationChanges.Count - before.AllowedConfigurationChanges.Count;
        int fileCount = after.AllowedFileChanges.Count - before.AllowedFileChanges.Count;
        int tableCount = after.AllowedTableChanges.Count - before.AllowedTableChanges.Count;
        int windowCount = after.MaintenanceWindows.Count - before.MaintenanceWindows.Count;
        return $"config={configCount:+#;-#;0}, files={fileCount:+#;-#;0}, tables={tableCount:+#;-#;0}, windows={windowCount:+#;-#;0}";
    }
}
