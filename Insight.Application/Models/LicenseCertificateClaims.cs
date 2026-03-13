namespace Insight.Application.Models;

/// <summary>
/// 许可证证书声明信息。
/// </summary>
/// <param name="LicenseKey">证书声明中的许可证标识。</param>
/// <param name="ExpiresAtUtc">证书声明中的过期时间（UTC）。</param>
/// <param name="Modules">证书声明中的授权模块集合（逗号分隔）。</param>
/// <param name="Features">证书声明中的授权功能集合（逗号分隔）。</param>
/// <param name="MaxNodes">证书声明中的最大节点限制。</param>
/// <param name="MaxDailyRequests">证书声明中的每日请求配额。</param>
/// <param name="MaxConcurrentSessions">证书声明中的并发会话配额。</param>
public sealed record LicenseCertificateClaims(
    string LicenseKey,
    DateTime ExpiresAtUtc,
    string? Modules,
    string? Features,
    int? MaxNodes,
    int? MaxDailyRequests,
    int? MaxConcurrentSessions);
