namespace Insight.Application.Modules.SystemManagement.Models;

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

/// <summary>
/// 服务器硬件完整性验证结果，包含状态、风险等级和破坏的具体信息。
/// </summary>
public class ServerHardwareIntegrityResult
{
    /// <summary>
    /// 获取或设置硬件状态（Intact=正常，Compromised=被破坏，Critical=严重）。
    /// </summary>
    public HardwareStatusEnum Status { get; set; } = HardwareStatusEnum.Intact;

    /// <summary>
    /// 获取或设置硬件风险等级。
    /// </summary>
    public HardwareRiskLevel RiskLevel { get; set; } = HardwareRiskLevel.Safe;

    /// <summary>
    /// 获取或设置异常原因的描述信息，例如"主板序列号不匹配"。
    /// </summary>
    public string? AnomalyReason { get; set; }

    /// <summary>
    /// 获取或设置发生更改的硬件组件列表，例如 ["CPU", "Motherboard"]。
    /// </summary>
    public List<string> ChangedComponents { get; set; } = [];

    /// <summary>
    /// 获取或设置验证执行时间（UTC）。
    /// </summary>
    public DateTime VerifiedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// 获取一个值，指示硬件状态是否健康（状态完好且风险等级不高于中风险）。
    /// </summary>
    public bool IsHealthy => Status == HardwareStatusEnum.Intact && RiskLevel <= HardwareRiskLevel.Medium;
}


