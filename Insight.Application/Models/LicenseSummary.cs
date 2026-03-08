namespace Insight.Application.Models;

/// <summary>
/// 授权查询摘要模型。
/// </summary>
/// <param name="LicenseId">授权主键</param>
/// <param name="LicenseKey">授权密钥</param>
/// <param name="Status">授权状态</param>
/// <param name="ActivatedAtUtc">激活时间（UTC）</param>
/// <param name="ExpiresAtUtc">过期时间（UTC）</param>
/// <param name="HardwareFingerprint">绑定硬件指纹</param>
public sealed record LicenseSummary(int LicenseId, string LicenseKey, string Status, DateTime? ActivatedAtUtc, DateTime ExpiresAtUtc, string? HardwareFingerprint);
