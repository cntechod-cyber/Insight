using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 获取系统完整性策略审计记录查询处理器。
/// </summary>
public sealed class GetSystemIntegrityPolicyAuditsQueryHandler : IQueryHandler<GetSystemIntegrityPolicyAuditsQuery, IPaginatedResult<SystemIntegrityPolicyAuditEntry>>
{
    /// <summary>
    /// 完整性策略审计存储接口。
    /// </summary>
    private readonly ISystemIntegrityPolicyAuditStore _auditStore;

    /// <summary>
    /// 初始化查询处理器实例。
    /// </summary>
    /// <param name="auditStore">完整性策略审计存储接口。</param>
    public GetSystemIntegrityPolicyAuditsQueryHandler(ISystemIntegrityPolicyAuditStore auditStore)
    {
        _auditStore = auditStore ?? throw new ArgumentNullException(nameof(auditStore));
    }

    /// <summary>
    /// 处理查询并返回分页审计记录。
    /// </summary>
    /// <param name="query">查询对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>分页审计记录。</returns>
    public Task<IResult<IPaginatedResult<SystemIntegrityPolicyAuditEntry>>> HandleAsync(GetSystemIntegrityPolicyAuditsQuery query, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        int page = Math.Max(query.Page, 1);
        int pageSize = Math.Clamp(query.PageSize, 1, 100);
        IReadOnlyCollection<SystemIntegrityPolicyAuditEntry> items = _auditStore.GetRecent(page, pageSize, out int totalCount);
        IPaginatedResult<SystemIntegrityPolicyAuditEntry> pagedResult = new PaginatedResult<SystemIntegrityPolicyAuditEntry>(items.ToList(), page - 1, pageSize, totalCount);
        IResult<IPaginatedResult<SystemIntegrityPolicyAuditEntry>> result = Result<IPaginatedResult<SystemIntegrityPolicyAuditEntry>>.Success(pagedResult);
        return Task.FromResult(result);
    }
}
