using Insight.Application.Models;

namespace Insight.Infrastructure.Interfaces;

/// <summary>
/// 服务器硬件基线存储接口。
/// </summary>
public interface IServerHardwareBaselineStore
{
    /// <summary>
    /// 加载当前服务器硬件基线快照。
    /// </summary>
    /// <returns>硬件基线快照；若尚未初始化则返回空。</returns>
    ServerHardwareSnapshot? LoadBaseline();

    /// <summary>
    /// 保存服务器硬件基线快照。
    /// </summary>
    /// <param name="snapshot">要保存的硬件基线快照。</param>
    void SaveBaseline(ServerHardwareSnapshot snapshot);
}