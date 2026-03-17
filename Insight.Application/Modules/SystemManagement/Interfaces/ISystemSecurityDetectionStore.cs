using Insight.Application.Modules.SystemManagement.Models;

namespace Insight.Application.Modules.SystemManagement.Interfaces;

/// <summary>
/// 系统安全检测事件存储接口。
/// </summary>
public interface ISystemSecurityDetectionStore
{
    /// <summary>
    /// 记录一条系统安全检测事件。
    /// </summary>
    /// <param name="entry">检测事件。</param>
    void Record(SystemSecurityDetectionEntry entry);

    /// <summary>
    /// 获取最近的系统安全检测事件。
    /// </summary>
    /// <param name="criteria">查询条件。</param>
    /// <returns>检测事件列表。</returns>
    IReadOnlyCollection<SystemSecurityDetectionEntry> GetRecent(SystemSecurityDetectionQueryCriteria criteria, out int totalCount);
}
