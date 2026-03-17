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
    /// <param name="limit">返回条数上限。</param>
    /// <param name="detector">检测器筛选条件。</param>
    /// <returns>检测事件列表。</returns>
    IReadOnlyCollection<SystemSecurityDetectionEntry> GetRecent(int limit, string? detector = null);
}
