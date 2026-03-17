namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 系统安全检测事件。
/// </summary>
/// <param name="Detector">检测器名称。</param>
/// <param name="SignalName">信号名称。</param>
/// <param name="Reason">触发原因。</param>
/// <param name="Target">命中的目标标识。</param>
/// <param name="Suppressed">是否已被抑制。</param>
/// <param name="SuppressionReason">抑制原因。</param>
/// <param name="DetectedAtUtc">检测时间（UTC）。</param>
public sealed record SystemSecurityDetectionEntry(string Detector, string SignalName, string Reason, string Target, bool Suppressed, string? SuppressionReason, DateTime DetectedAtUtc);
