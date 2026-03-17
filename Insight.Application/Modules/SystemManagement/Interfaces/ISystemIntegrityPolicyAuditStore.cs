using Insight.Application.Modules.SystemManagement.Models;

namespace Insight.Application.Modules.SystemManagement.Interfaces;

/// <summary>
/// 系统完整性策略审计存储接口。
/// </summary>
public interface ISystemIntegrityPolicyAuditStore
{
    /// <summary>
    /// 记录一条完整性策略审计事件。
    /// </summary>
    /// <param name="entry">审计记录。</param>
    void Record(SystemIntegrityPolicyAuditEntry entry);

    /// <summary>
    /// 获取最近的完整性策略审计记录。
    /// </summary>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="totalCount">总记录数。</param>
    /// <returns>审计记录列表。</returns>
    IReadOnlyCollection<SystemIntegrityPolicyAuditEntry> GetRecent(int page, int pageSize, out int totalCount);
}
