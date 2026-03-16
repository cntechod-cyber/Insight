using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Models.Enums;

namespace Insight.Infrastructure.Modules.SystemManagement.Services;

/// <summary>
/// 基于内存的系统保护状态存储实现。
/// </summary>
public sealed class InMemorySystemProtectionStateStore : ISystemProtectionStateStore
{
    /// <summary>
    /// 并发同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

    /// <summary>
    /// 当前系统保护状态快照。
    /// </summary>
    private SystemProtectionStateSnapshot _current = new(SystemProtectionMode.Normal, "system initialized", DateTime.UtcNow);

    /// <summary>
    /// 获取当前系统保护状态快照。
    /// </summary>
    /// <returns>当前保护状态快照。</returns>
    public SystemProtectionStateSnapshot GetCurrent()
    {
        lock (_syncRoot)
        {
            return _current;
        }
    }

    /// <summary>
    /// 设置系统保护模式并更新状态快照。
    /// </summary>
    /// <param name="mode">目标保护模式。</param>
    /// <param name="reason">切换原因。</param>
    /// <param name="updatedAtUtc">切换时间（UTC）。</param>
    public void SetMode(SystemProtectionMode mode, string reason, DateTime updatedAtUtc, string? changedBy = null)
    {
        string normalizedReason = string.IsNullOrWhiteSpace(reason) ? "manual operation" : reason.Trim();
        lock (_syncRoot)
        {
            _current = new SystemProtectionStateSnapshot(mode, normalizedReason, updatedAtUtc);
        }
    }
}



