namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 系统完整性策略审计记录。
/// </summary>
/// <param name="ChangedAtUtc">变更时间（UTC）。</param>
/// <param name="ChangedBy">变更人。</param>
/// <param name="Summary">变更摘要。</param>
public sealed record SystemIntegrityPolicyAuditEntry(DateTime ChangedAtUtc, string ChangedBy, string Summary);
