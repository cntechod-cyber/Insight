namespace Insight.Application.Core.Enums;

/// <summary>
/// 模块保护模式。
/// </summary>
public enum ModuleProtectionMode
{
    /// <summary>
    /// 正常模式。
    /// </summary>
    Normal = 0,

    /// <summary>
    /// 只读降级模式。
    /// </summary>
    ReadOnlyDegraded = 1,

    /// <summary>
    /// 恢复模式。
    /// </summary>
    Recovery = 2,

    /// <summary>
    /// 挂起模式。
    /// </summary>
    Suspended = 3
}
