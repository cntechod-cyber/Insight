using Insight.Models.Enums;

namespace Insight.Models.Entities;

/// <summary>
/// 系统保护状态历史记录实体。
/// </summary>
public sealed class SystemProtectionStateHistory : BaseEntity
{
    /// <summary>
    /// 保护模式。
    /// </summary>
    public SystemProtectionMode Mode { get; set; } = SystemProtectionMode.Normal;

    /// <summary>
    /// 变更原因。
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// 变更执行人。
    /// </summary>
    public string ChangedBy { get; set; } = "system";

    /// <summary>
    /// 变更时间（UTC）。
    /// </summary>
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
}