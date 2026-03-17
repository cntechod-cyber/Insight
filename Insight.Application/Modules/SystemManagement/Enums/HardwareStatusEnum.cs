namespace Insight.Application.Modules.SystemManagement.Enums;

/// <summary>
/// 枚举：服务器硬件状态。
/// </summary>
public enum HardwareStatusEnum
{
    /// <summary>
    /// 完好：硬件未被修改。
    /// </summary>
    Intact = 0,

    /// <summary>
    /// 被破坏：检测到硬件组件被替换或修改。
    /// </summary>
    Compromised = 1,

    /// <summary>
    /// 严重威胁：多个硬件组件被替换，系统可能被严重入侵。
    /// </summary>
    Critical = 2
}
