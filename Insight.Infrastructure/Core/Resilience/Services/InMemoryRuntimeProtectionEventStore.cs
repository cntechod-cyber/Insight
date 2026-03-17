using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;

namespace Insight.Infrastructure.Core.Resilience.Services;

/// <summary>
/// 基于内存的运行时保护事件存储实现。
/// </summary>
public sealed class InMemoryRuntimeProtectionEventStore : IRuntimeProtectionEventStore
{
    /// <summary>
    /// 默认最大保留事件数。
    /// </summary>
    private const int MaxEntries = 200;

    /// <summary>
    /// 并发同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

    /// <summary>
    /// 运行时保护事件集合。
    /// </summary>
    private readonly LinkedList<RuntimeProtectionEventEntry> _entries = new();

    /// <summary>
    /// 记录一条运行时保护事件。
    /// </summary>
    /// <param name="entry">事件记录。</param>
    public void Record(RuntimeProtectionEventEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        lock (_syncRoot)
        {
            _entries.AddFirst(entry);
            while (_entries.Count > MaxEntries)
            {
                _entries.RemoveLast();
            }
        }
    }

    /// <summary>
    /// 获取全部运行时保护事件。
    /// </summary>
    /// <returns>事件记录集合。</returns>
    public IReadOnlyCollection<RuntimeProtectionEventEntry> GetAll()
    {
        lock (_syncRoot)
        {
            return _entries.ToArray();
        }
    }

    /// <summary>
    /// 获取最近的运行时保护事件。
    /// </summary>
    /// <param name="limit">返回数量上限。</param>
    /// <returns>事件记录集合。</returns>
    public IReadOnlyCollection<RuntimeProtectionEventEntry> GetRecent(int limit)
    {
        int normalizedLimit = limit > 0 ? limit : 20;
        lock (_syncRoot)
        {
            return _entries.Take(normalizedLimit).ToArray();
        }
    }
}
