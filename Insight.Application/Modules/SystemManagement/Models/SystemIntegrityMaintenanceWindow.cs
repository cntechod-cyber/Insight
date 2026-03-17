namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 系统完整性维护窗口。
/// </summary>
/// <param name="StartUtc">开始时间（UTC）。</param>
/// <param name="EndUtc">结束时间（UTC）。</param>
/// <param name="Reason">维护原因。</param>
/// <param name="AllowedTargets">允许变更的目标列表。</param>
public sealed record SystemIntegrityMaintenanceWindow(DateTime StartUtc, DateTime EndUtc, string Reason, IReadOnlyCollection<string> AllowedTargets);
