namespace Insight.Application.Core.Enums;

/// <summary>
/// 系统保护操作类型枚举。
/// </summary>
public enum SystemProtectionOperationKind
{
    /// <summary>
    /// 未知操作类型。
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// 读操作。
    /// </summary>
    Read = 1,

    /// <summary>
    /// 写操作。
    /// </summary>
    Write = 2,

    /// <summary>
    /// 恢复操作。
    /// </summary>
    Recovery = 3,

    /// <summary>
    /// 保护控制操作。
    /// </summary>
    Control = 4,

    /// <summary>
    /// 认证操作。
    /// </summary>
    Authentication = 5
}
