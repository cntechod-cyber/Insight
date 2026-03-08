namespace Insight.Application.Models;

/// <summary>
/// 系统状态摘要模型。
/// </summary>
/// <param name="LicenseCount">授权数量</param>
/// <param name="HardwareProfileCount">硬件画像数量</param>
/// <param name="AdminKeyCount">管理员密钥数量</param>
/// <param name="RecoveryTokenCount">恢复令牌数量</param>
/// <param name="CheckedAtUtc">查询时间（UTC）</param>
public sealed record SystemStatusSummary(int LicenseCount, int HardwareProfileCount, int AdminKeyCount, int RecoveryTokenCount, DateTime CheckedAtUtc);
