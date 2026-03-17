using Insight.Application.Modules.SystemManagement.Enums;

namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 服务器硬件完整性验证结果，包含状态、风险等级和破坏的具体信息。
/// </summary>
public class ServerHardwareIntegrityResult
{
    /// <summary>
    /// 获取或设置硬件状态。
    /// </summary>
    public HardwareStatusEnum Status { get; set; } = HardwareStatusEnum.Intact;

    /// <summary>
    /// 获取或设置硬件风险等级。
    /// </summary>
    public HardwareRiskLevel RiskLevel { get; set; } = HardwareRiskLevel.Safe;

    /// <summary>
    /// 获取或设置异常原因描述。
    /// </summary>
    public string? AnomalyReason { get; set; }

    /// <summary>
    /// 获取或设置发生变化的硬件组件列表。
    /// </summary>
    public List<string> ChangedComponents { get; set; } = [];

    /// <summary>
    /// 获取或设置验证执行时间（UTC）。
    /// </summary>
    public DateTime VerifiedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// 获取一个值，指示硬件状态是否健康。
    /// </summary>
    public bool IsHealthy => Status == HardwareStatusEnum.Intact && RiskLevel <= HardwareRiskLevel.Medium;
}
