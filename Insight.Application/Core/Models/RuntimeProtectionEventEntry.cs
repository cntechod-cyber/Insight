using Insight.Application.Core.Enums;

namespace Insight.Application.Core.Models;

/// <summary>
/// 运行时保护事件记录。
/// </summary>
/// <param name="Kind">事件类型。</param>
/// <param name="ComponentName">组件名称。</param>
/// <param name="ModuleName">模块名称。</param>
/// <param name="Detail">事件明细。</param>
/// <param name="OccurredAtUtc">发生时间（UTC）。</param>
public sealed record RuntimeProtectionEventEntry(
    RuntimeProtectionEventKind Kind,
    string ComponentName,
    string? ModuleName,
    string Detail,
    DateTime OccurredAtUtc);
