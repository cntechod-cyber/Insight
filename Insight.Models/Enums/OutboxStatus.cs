namespace Insight.Models.Enums;

/// <summary>
/// Outbox 消息状态枚举。
/// </summary>
public enum OutboxStatus
{
    /// <summary>
    /// 待处理。
    /// </summary>
    Pending = 0,

    /// <summary>
    /// 处理中。
    /// </summary>
    Processing = 1,

    /// <summary>
    /// 已完成。
    /// </summary>
    Completed = 2,

    /// <summary>
    /// 处理失败。
    /// </summary>
    Failed = 3,

    /// <summary>
    /// 死信。
    /// </summary>
    DeadLetter = 4
}
