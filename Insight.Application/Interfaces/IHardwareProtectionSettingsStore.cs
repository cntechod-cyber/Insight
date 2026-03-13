using Insight.Application.Models;

namespace Insight.Application.Interfaces;

/// <summary>
/// 硬件保护设置存储接口。
/// </summary>
public interface IHardwareProtectionSettingsStore
{
    /// <summary>
    /// 获取当前生效的硬件保护设置快照。
    /// </summary>
    /// <returns>硬件保护设置快照。</returns>
    HardwareProtectionSettingsSnapshot GetCurrent();

    /// <summary>
    /// 保存硬件保护设置快照。
    /// </summary>
    /// <param name="snapshot">设置快照。</param>
    /// <param name="changedBy">变更执行人。</param>
    /// <param name="updatedAtUtc">变更时间（UTC）。</param>
    void SetCurrent(HardwareProtectionSettingsSnapshot snapshot, string? changedBy, DateTime updatedAtUtc);
}