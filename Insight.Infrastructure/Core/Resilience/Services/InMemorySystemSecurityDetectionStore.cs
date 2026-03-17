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
    /// <param name="criteria">查询条件。</param>
    /// <param name="totalCount">总记录数。</param>
    /// <returns>检测事件列表。</returns>
    public IReadOnlyCollection<SystemSecurityDetectionEntry> GetRecent(SystemSecurityDetectionQueryCriteria criteria, out int totalCount)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        int page = Math.Max(1, criteria.Page);
        int pageSize = Math.Clamp(criteria.PageSize, 1, 200);

        lock (_syncRoot)
        {
            IEnumerable<SystemSecurityDetectionEntry> query = _entries;
            if (!string.IsNullOrWhiteSpace(criteria.Detector))
            {
                query = query.Where(item => string.Equals(item.Detector, criteria.Detector, StringComparison.OrdinalIgnoreCase));
            }

            if (criteria.FromUtc.HasValue)
            {
                query = query.Where(item => item.DetectedAtUtc >= criteria.FromUtc.Value);
            }

            if (criteria.ToUtc.HasValue)
            {
                query = query.Where(item => item.DetectedAtUtc <= criteria.ToUtc.Value);
            }

            SystemSecurityDetectionEntry[] filtered = query.ToArray();
            totalCount = filtered.Length;
            return filtered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToArray();
        }
    }
}
