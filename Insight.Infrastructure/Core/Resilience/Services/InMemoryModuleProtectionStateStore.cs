using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;

namespace Insight.Infrastructure.Core.Resilience.Services;

/// <summary>
/// 基于内存的模块保护状态存储实现。
/// </summary>
public sealed class InMemoryModuleProtectionStateStore : IModuleProtectionStateStore
{
    /// <summary>
    /// 并发同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

    /// <summary>
    /// 模块保护状态集合。
    /// </summary>
    private readonly Dictionary<string, ModuleProtectionStateSnapshot> _states = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 获取模块当前保护状态。
    /// </summary>
    /// <param name="moduleName">模块名称。</param>
    /// <returns>模块保护状态快照。</returns>
    public ModuleProtectionStateSnapshot GetCurrent(string moduleName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleName);

        lock (_syncRoot)
        {
            if (_states.TryGetValue(moduleName, out ModuleProtectionStateSnapshot? snapshot))
            {
                return snapshot;
            }

            return new ModuleProtectionStateSnapshot(moduleName, ModuleProtectionMode.Normal, "module initialized", DateTime.UtcNow);
        }
    }

    /// <summary>
    /// 获取全部模块保护状态。
    /// </summary>
    /// <returns>模块保护状态快照集合。</returns>
    public IReadOnlyCollection<ModuleProtectionStateSnapshot> GetAll()
    {
        lock (_syncRoot)
        {
            return _states.Values.ToArray();
        }
    }

    /// <summary>
    /// 设置模块保护模式。
    /// </summary>
    /// <param name="moduleName">模块名称。</param>
    /// <param name="mode">目标保护模式。</param>
    /// <param name="reason">变更原因。</param>
    /// <param name="updatedAtUtc">变更时间。</param>
    /// <param name="changedBy">变更操作人。</param>
    public void SetMode(string moduleName, ModuleProtectionMode mode, string reason, DateTime updatedAtUtc, string? changedBy = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleName);

        lock (_syncRoot)
        {
            _states[moduleName] = new ModuleProtectionStateSnapshot(
                moduleName,
                mode,
                string.IsNullOrWhiteSpace(reason) ? "module protection changed" : reason.Trim(),
                updatedAtUtc);
        }
    }
}
