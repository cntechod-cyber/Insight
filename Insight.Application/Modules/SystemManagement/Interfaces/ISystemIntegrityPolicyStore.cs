using Insight.Application.Modules.SystemManagement.Models;

namespace Insight.Application.Modules.SystemManagement.Interfaces;

/// <summary>
/// 系统完整性策略存储接口。
/// </summary>
public interface ISystemIntegrityPolicyStore
{
    /// <summary>
    /// 获取当前系统完整性策略快照。
    /// </summary>
    /// <returns>系统完整性策略快照。</returns>
    SystemIntegrityPolicySnapshot GetCurrent();

    /// <summary>
    /// 保存系统完整性策略快照。
    /// </summary>
    /// <param name="snapshot">策略快照。</param>
    void Save(SystemIntegrityPolicySnapshot snapshot);
}
