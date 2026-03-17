using Insight.Application.Modules.SystemManagement.Models;

namespace Insight.Application.Modules.SystemManagement.Interfaces;

/// <summary>
/// 入侵检测策略存储接口。
/// </summary>
public interface IIntrusionDetectionPolicyStore
{
    /// <summary>
    /// 获取当前入侵检测策略快照。
    /// </summary>
    /// <returns>入侵检测策略快照。</returns>
    IntrusionDetectionPolicySnapshot GetCurrent();

    /// <summary>
    /// 保存入侵检测策略快照。
    /// </summary>
    /// <param name="snapshot">策略快照。</param>
    void Save(IntrusionDetectionPolicySnapshot snapshot);
}
