using Insight.Models.Enums;

namespace Insight.Application.Core.Models;

/// <summary>
/// 系统保护信号模型。
/// </summary>
/// <param name="Source">信号来源。</param>
/// <param name="Name">信号名称。</param>
/// <param name="Reason">信号原因。</param>
/// <param name="SuggestedMode">建议切换的保护模式。</param>
/// <param name="Threshold">信号触发阈值。</param>
/// <param name="OccurredAtUtc">信号发生时间（UTC）。</param>
public sealed record SystemProtectionSignal(
    string Source,
    string Name,
    string Reason,
    SystemProtectionMode SuggestedMode,
    int Threshold,
    DateTime OccurredAtUtc);
