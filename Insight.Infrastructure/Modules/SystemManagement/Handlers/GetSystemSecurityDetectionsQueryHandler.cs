using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 获取系统安全检测事件查询处理器。
/// </summary>
public sealed class GetSystemSecurityDetectionsQueryHandler : IQueryHandler<GetSystemSecurityDetectionsQuery, IPaginatedResult<SystemSecurityDetectionEntry>>
{
    /// <summary>
    /// 系统安全检测事件存储接口。
    /// </summary>
    private readonly ISystemSecurityDetectionStore _detectionStore;

    /// <summary>
    /// 初始化查询处理器实例。
    /// </summary>
    /// <param name="detectionStore">系统安全检测事件存储接口。</param>
    public GetSystemSecurityDetectionsQueryHandler(ISystemSecurityDetectionStore detectionStore)
    {
        _detectionStore = detectionStore ?? throw new ArgumentNullException(nameof(detectionStore));
    }

    /// <summary>
    /// 处理查询并返回系统安全检测事件列表。
    /// </summary>
    /// <param name="query">查询对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>系统安全检测事件列表。</returns>
    public Task<IResult<IPaginatedResult<SystemSecurityDetectionEntry>>> HandleAsync(GetSystemSecurityDetectionsQuery query, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        SystemSecurityDetectionQueryCriteria criteria = new(query.Page, query.PageSize, query.Detector, query.FromUtc, query.ToUtc);
        IReadOnlyCollection<SystemSecurityDetectionEntry> items = _detectionStore.GetRecent(criteria, out int totalCount);
        IPaginatedResult<SystemSecurityDetectionEntry> pagedResult = new PaginatedResult<SystemSecurityDetectionEntry>(
            items.ToList(),
            Math.Max(criteria.Page, 1) - 1,
            Math.Clamp(criteria.PageSize, 1, 200),
            totalCount);
        IResult<IPaginatedResult<SystemSecurityDetectionEntry>> result = Result<IPaginatedResult<SystemSecurityDetectionEntry>>.Success(pagedResult);
        return Task.FromResult(result);
    }
}
