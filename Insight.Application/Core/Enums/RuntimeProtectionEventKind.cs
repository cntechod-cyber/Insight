namespace Insight.Application.Core.Enums;

/// <summary>
/// 运行时保护事件类型。
/// </summary>
public enum RuntimeProtectionEventKind
{
    /// <summary>
    /// 检测到组件异常。
    /// </summary>
    AnomalyDetected = 0,

    /// <summary>
    /// 已触发恢复尝试。
    /// </summary>
    RecoveryAttempted = 1,

    /// <summary>
    /// 组件恢复成功。
    /// </summary>
    RecoverySucceeded = 2,

    /// <summary>
    /// 组件恢复失败。
    /// </summary>
    RecoveryFailed = 3,

    /// <summary>
    /// 模块保护已激活。
    /// </summary>
    ModuleProtectionActivated = 4,

    /// <summary>
    /// 模块保护已恢复。
    /// </summary>
    ModuleProtectionRestored = 5,

    /// <summary>
    /// 系统保护已恢复。
    /// </summary>
    SystemProtectionRestored = 6,

    /// <summary>
    /// 已升级为系统保护信号。
    /// </summary>
    SystemProtectionEscalated = 7
}
