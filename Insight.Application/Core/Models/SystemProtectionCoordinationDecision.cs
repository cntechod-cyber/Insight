using Insight.Models.Enums;

namespace Insight.Application.Core.Models;

/// <summary>
/// 系统保护协调决策模型。
/// </summary>
/// <param name="ShouldRecommend">是否应建议切换保护模式。</param>
/// <param name="ShouldApply">是否应自动应用保护模式。</param>
/// <param name="Mode">建议或应用的保护模式。</param>
/// <param name="Reason">决策原因。</param>
/// <param name="ObservedCount">当前窗口内观测到的信号数量。</param>
/// <param name="Threshold">触发阈值。</param>
public sealed record SystemProtectionCoordinationDecision(
    bool ShouldRecommend,
    bool ShouldApply,
    SystemProtectionMode Mode,
    string Reason,
    int ObservedCount,
    int Threshold);
