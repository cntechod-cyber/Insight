using Insight.Application.Modules.FeatureFlags.Models;

using Insight.Models.Enums;

namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 系统保护模式变更结果。
/// </summary>
/// <param name="Mode">当前系统保护模式。</param>
/// <param name="Reason">模式变更原因。</param>
/// <param name="ChangedAtUtc">变更时间（UTC）。</param>
/// <param name="ChangedBy">变更操作人。</param>
public sealed record SystemProtectionModeResult(SystemProtectionMode Mode, string Reason, DateTime ChangedAtUtc, string ChangedBy);



