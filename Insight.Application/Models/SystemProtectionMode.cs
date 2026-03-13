namespace Insight.Application.Models;

/// <summary>
/// 系统保护模式枚举。
/// </summary>
public enum SystemProtectionMode
{
    /// <summary>
    /// 正常模式，允许所有符合权限的请求。
    /// </summary>
    Normal = 0,

    /// <summary>
    /// 只读降级模式，仅允许查询与恢复类请求。
    /// </summary>
    ReadOnlyDegraded = 1,

    /// <summary>
    /// 恢复模式，仅允许系统恢复相关操作。
    /// </summary>
    Recovery = 2,

    /// <summary>
    /// 紧急锁定模式，拒绝绝大多数请求。
    /// </summary>
    EmergencyLocked = 3,

    /// <summary>
    /// 回滚模式，系统处于回滚窗口期。
    /// </summary>
    Rollback = 4
}
