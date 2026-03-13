using Insight.Application.Models;

namespace Insight.Application.Interfaces;

/// <summary>
/// 硬件看门狗状态存储接口。
/// </summary>
public interface IHardwareWatchdogStatusStore
{
    /// <summary>
    /// 获取当前看门狗状态快照。
    /// </summary>
    /// <returns>看门狗状态快照。</returns>
    HardwareWatchdogStatusSnapshot GetCurrent();

    /// <summary>
    /// 更新看门狗状态快照。
    /// </summary>
    /// <param name="snapshot">最新状态快照。</param>
    void Report(HardwareWatchdogStatusSnapshot snapshot);
}