namespace Insight.Application.Modules.SystemManagement.Enums;

/// <summary>
/// 枚举：服务器硬件检查的风险等级。
/// </summary>
public enum HardwareRiskLevel
{
    /// <summary>
    /// 安全：硬件未修改。
    /// </summary>
    Safe = 0,

    /// <summary>
    /// 低风险：检测到轻微的软件级别更改（如驱动更新）。
    /// </summary>
    Low = 1,

    /// <summary>
    /// 中风险：检测到操作系统或固件更新。
    /// </summary>
    Medium = 2,

    /// <summary>
    /// 高风险：检测到硬件组件替换。
    /// </summary>
    High = 3,

    /// <summary>
    /// 严重：多个硬件组件被替换或系统可能被入侵。
    /// </summary>
    Critical = 4
}
