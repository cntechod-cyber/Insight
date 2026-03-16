using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Models.Enums;

namespace Insight.Application.Modules.SystemManagement.Interfaces;

/// <summary>
/// 系统保护状态存储接口。
/// </summary>
public interface ISystemProtectionStateStore
{
    /// <summary>
    /// 获取当前系统保护状态快照。
    /// </summary>
    /// <returns>当前保护状态快照。</returns>
    SystemProtectionStateSnapshot GetCurrent();

    /// <summary>
    /// 设置系统保护模式并记录原因与时间。
    /// </summary>
    /// <param name="mode">目标保护模式。</param>
    /// <param name="reason">切换原因。</param>
    /// <param name="updatedAtUtc">切换时间（UTC）。</param>
    /// <param name="changedBy">变更执行人。</param>
    void SetMode(SystemProtectionMode mode, string reason, DateTime updatedAtUtc, string? changedBy = null);
}



