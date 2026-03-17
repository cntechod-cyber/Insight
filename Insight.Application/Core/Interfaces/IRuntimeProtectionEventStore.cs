using Insight.Application.Core.Models;

namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 运行时保护事件存储接口。
/// </summary>
public interface IRuntimeProtectionEventStore
{
    /// <summary>
    /// 记录一条运行时保护事件。
    /// </summary>
    /// <param name="entry">事件记录。</param>
    void Record(RuntimeProtectionEventEntry entry);

    /// <summary>
    /// 获取全部运行时保护事件。
    /// </summary>
    /// <returns>事件记录集合。</returns>
    IReadOnlyCollection<RuntimeProtectionEventEntry> GetAll();

    /// <summary>
    /// 获取最近的运行时保护事件。
    /// </summary>
    /// <param name="limit">返回数量上限。</param>
    /// <returns>事件记录集合。</returns>
    IReadOnlyCollection<RuntimeProtectionEventEntry> GetRecent(int limit);
}
