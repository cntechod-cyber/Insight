using Insight.Models.Enums;

namespace Insight.Models.Entities;

/// <summary>
/// 系统保护状态持久化实体。
/// </summary>
public sealed class SystemProtectionState : BaseEntity
{
    /// <summary>
    /// 状态记录名称。
    /// 当前实现固定为 Current。
    /// </summary>
    public string Name { get; set; } = "Current";

    /// <summary>
    /// 当前系统保护模式。
    /// </summary>
    public SystemProtectionMode Mode { get; set; } = SystemProtectionMode.Normal;

    /// <summary>
    /// 当前模式变更原因。
    /// </summary>
    public string Reason { get; set; } = "system initialized";

    /// <summary>
    /// 当前模式更新时间（UTC）。
    /// </summary>
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}