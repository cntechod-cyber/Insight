using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;

namespace Insight.Infrastructure.Core.Resilience.Services;

/// <summary>
/// 基于内存的系统完整性策略审计存储。
/// </summary>
public sealed class InMemorySystemIntegrityPolicyAuditStore : ISystemIntegrityPolicyAuditStore
{
    /// <summary>
    /// 最大保留条数。
    /// </summary>
    private const int MaxEntries = 200;

    /// <summary>
    /// 审计记录列表。
    /// </summary>
    private readonly LinkedList<SystemIntegrityPolicyAuditEntry> _entries = new();

    /// <summary>
    /// 并发同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

    /// <summary>
    /// 记录一条完整性策略审计事件。
    /// </summary>
    /// <param name="entry">审计记录。</param>
    public void Record(SystemIntegrityPolicyAuditEntry entry)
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
    /// 获取最近的完整性策略审计记录。
    /// </summary>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="totalCount">总记录数。</param>
    /// <returns>审计记录列表。</returns>
    public IReadOnlyCollection<SystemIntegrityPolicyAuditEntry> GetRecent(int page, int pageSize, out int totalCount)
    {
        int normalizedPage = Math.Max(page, 1);
        int normalizedPageSize = Math.Clamp(pageSize, 1, 100);

        lock (_syncRoot)
        {
            SystemIntegrityPolicyAuditEntry[] items = _entries.ToArray();
            totalCount = items.Length;
            return items
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .ToArray();
        }
    }
}
