namespace Insight.Models.Entities;

/// <summary>
/// 许可证周期配额使用记录。
/// </summary>
public class LicenseUsageQuota : BaseEntity
{
    /// <summary>
    /// 许可证主键。
    /// </summary>
    public int LicenseId { get; set; }

    /// <summary>
    /// 配额权限键。
    /// </summary>
    public string PermissionKey { get; set; } = string.Empty;

    /// <summary>
    /// 周期起始时间（UTC）。
    /// </summary>
    public DateTime PeriodStartUtc { get; set; }

    /// <summary>
    /// 周期秒数。
    /// </summary>
    public int PeriodSeconds { get; set; }

    /// <summary>
    /// 已使用次数。
    /// </summary>
    public int UsedCount { get; set; }
}
