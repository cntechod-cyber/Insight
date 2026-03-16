namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 系统状态摘要。
/// </summary>
/// <param name="HardwareProfileCount">硬件画像数量。</param>
/// <param name="AdminKeyCount">管理员密钥数量。</param>
/// <param name="RecoveryTokenCount">恢复令牌数量。</param>
/// <param name="CheckedAtUtc">检查时间（UTC）。</param>
public sealed record SystemStatusSummary(
    int HardwareProfileCount,
    int AdminKeyCount,
    int RecoveryTokenCount,
    DateTime CheckedAtUtc);

