using Insight.Application.Modules.FeatureFlags.Models;

namespace Insight.Application.Modules.SystemManagement.Interfaces;

/// <summary>
/// 服务器硬件检测器接口，用于采集和验证服务器硬件信息。
/// </summary>
public interface IServerHardwareDetector
{
    /// <summary>
    /// 异步采集服务器当前硬件状态快照。
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>当前硬件状态快照，包含 CPU、主板、存储、网络等关键信息</returns>
    Task<ServerHardwareSnapshot> CaptureHardwareStateAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 验证服务器硬件完整性，比较传入的硬件快照与基线状态。
    /// </summary>
    /// <param name="hardwareSnapshot">硬件状态快照</param>
    /// <returns>硬件完整性验证结果，包含状态、风险等级和具体破坏信息</returns>
    ServerHardwareIntegrityResult VerifyHardwareIntegrity(ServerHardwareSnapshot hardwareSnapshot);
}



