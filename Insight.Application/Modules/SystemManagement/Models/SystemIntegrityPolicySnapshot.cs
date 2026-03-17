namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 系统完整性策略快照。
/// </summary>
/// <param name="AllowedConfigurationChanges">允许变更的配置节列表。</param>
/// <param name="AllowedFileChanges">允许变更的文件列表。</param>
/// <param name="AllowedTableChanges">允许变更的关键表列表。</param>
/// <param name="MaintenanceWindows">维护窗口列表。</param>
/// <param name="UpdatedAtUtc">更新时间（UTC）。</param>
/// <param name="UpdatedBy">更新人。</param>
public sealed record SystemIntegrityPolicySnapshot(IReadOnlyCollection<string> AllowedConfigurationChanges, IReadOnlyCollection<string> AllowedFileChanges, IReadOnlyCollection<string> AllowedTableChanges, IReadOnlyCollection<SystemIntegrityMaintenanceWindow> MaintenanceWindows, DateTime UpdatedAtUtc, string UpdatedBy);
