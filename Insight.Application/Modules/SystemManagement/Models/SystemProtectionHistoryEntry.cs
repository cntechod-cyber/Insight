using Insight.Models.Enums;

namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 系统保护状态历史项。
/// </summary>
public sealed record SystemProtectionHistoryEntry(SystemProtectionMode Mode, string Reason, string ChangedBy, DateTime ChangedAtUtc);

