namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 入侵检测策略快照。
/// </summary>
/// <param name="TrustedClientIps">可信客户端 IP 列表。</param>
/// <param name="InternalScannerTokens">内部扫描器标识列表。</param>
/// <param name="AllowedProbePaths">允许探测的路径列表。</param>
/// <param name="UpdatedAtUtc">更新时间（UTC）。</param>
/// <param name="UpdatedBy">更新人。</param>
public sealed record IntrusionDetectionPolicySnapshot(IReadOnlyCollection<string> TrustedClientIps, IReadOnlyCollection<string> InternalScannerTokens, IReadOnlyCollection<string> AllowedProbePaths, DateTime UpdatedAtUtc, string UpdatedBy);
