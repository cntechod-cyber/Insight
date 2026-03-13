namespace Insight.Application.Models;

/// <summary>
/// 许可证授权能力校验结果。
/// </summary>
/// <param name="IsAllowed">是否允许访问目标能力。</param>
/// <param name="ErrorCode">拒绝访问时的错误编码。</param>
/// <param name="ErrorMessage">拒绝访问时的错误描述。</param>
public sealed record LicenseEntitlementCheckResult(bool IsAllowed, string? ErrorCode, string? ErrorMessage);
