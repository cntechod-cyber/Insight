using Insight.Application.Core.Enums;

namespace Insight.Application.Core.Models;

/// <summary>
/// 模块保护状态快照。
/// </summary>
/// <param name="ModuleName">模块名称。</param>
/// <param name="Mode">保护模式。</param>
/// <param name="Reason">原因。</param>
/// <param name="UpdatedAtUtc">更新时间。</param>
public sealed record ModuleProtectionStateSnapshot(string ModuleName, ModuleProtectionMode Mode, string Reason, DateTime UpdatedAtUtc);
