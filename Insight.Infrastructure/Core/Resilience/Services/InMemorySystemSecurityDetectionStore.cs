using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;

namespace Insight.Infrastructure.Core.Resilience.Services;

/// <summary>
/// 基于内存的系统安全检测事件存储。
/// </summary>
public sealed class InMemorySystemSecurityDetectionStore : ISystemSecurityDetectionStore
{
    /// <summary>
    /// 最大保留条数。
    /// </summary>
    private const int MaxEntries = 500;

    /// <summary>
    /// 检测事件列表。
    /// </summary>
    private readonly LinkedList<SystemSecurityDetectionEntry> _entries = new();

    /// <summary>
    /// 并发同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

    /// <summary>
    /// 记录一条系统安全检测事件。
    /// </summary>
    /// <param name="entry">检测事件。</param>
    public void Record(SystemSecurityDetectionEntry entry)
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
    /// 获取最近的系统安全检测事件。
    /// </summary>
    /// <param name="limit">返回条数上限。</param>
    /// <param name="detector">检测器筛选条件。</param>
    /// <returns>检测事件列表。</returns>
    public IReadOnlyCollection<SystemSecurityDetectionEntry> GetRecent(int limit, string? detector = null)
    {
        int normalizedLimit = Math.Clamp(limit, 1, 200);

        lock (_syncRoot)
        {
            IEnumerable<SystemSecurityDetectionEntry> query = _entries;
            if (!string.IsNullOrWhiteSpace(detector))
            {
                query = query.Where(item => string.Equals(item.Detector, detector, StringComparison.OrdinalIgnoreCase));
            }

            return query
                .Take(normalizedLimit)
                .ToArray();
        }
    }
}
