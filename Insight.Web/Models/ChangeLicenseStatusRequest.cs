using Insight.Models.Enums;

namespace Insight.Web.Models;

/// <summary>
/// 改变许可证状态请求。
/// </summary>
public class ChangeLicenseStatusRequest
{
    /// <summary>
    /// 获取或设置状态改变操作。
    /// </summary>
    public LicenseStatusChangeOperation Operation { get; set; }

    /// <summary>
    /// 获取或设置续期天数（仅用于 Renew 操作，默认 30 天）。
    /// </summary>
    public int? RenewDays { get; set; } = 30;

    /// <summary>
    /// 获取或设置改变原因（用于审计）。
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// 获取或设置幂等键。
    /// </summary>
    public string IdempotencyKey { get; set; } = string.Empty;
}
