namespace Insight.Application.Commands;

/// <summary>
/// 授权激活响应模型。
/// </summary>
/// <param name="licenseId">授权主键。</param>
/// <param name="licenseKey">授权码。</param>
/// <param name="status">授权状态。</param>
/// <param name="activatedAtUtc">激活时间（UTC）。</param>
public sealed record LicenseActivationResult(int LicenseId, string LicenseKey, string Status, DateTime ActivatedAtUtc);
