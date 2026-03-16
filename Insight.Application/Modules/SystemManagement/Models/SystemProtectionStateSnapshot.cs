using Insight.Models.Enums;

namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 系统保护状态快照。
/// </summary>
/// <param name="Mode">当前系统保护模式。</param>
/// <param name="Reason">模式切换原因。</param>
/// <param name="UpdatedAtUtc">模式最后更新时间（UTC）。</param>
public sealed record SystemProtectionStateSnapshot(SystemProtectionMode Mode, string Reason, DateTime UpdatedAtUtc);


