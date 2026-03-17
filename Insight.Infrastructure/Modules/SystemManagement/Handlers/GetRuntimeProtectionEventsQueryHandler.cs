using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 获取运行时保护事件分页列表查询处理器。
/// </summary>
public sealed class GetRuntimeProtectionEventsQueryHandler : IQueryHandler<GetRuntimeProtectionEventsQuery, IPaginatedResult<RuntimeProtectionEventEntry>>
{
    /// <summary>
    /// 运行时保护事件存储接口。
    /// </summary>
    private readonly IRuntimeProtectionEventStore _runtimeProtectionEventStore;

    /// <summary>
    /// 初始化查询处理器实例。
    /// </summary>
    /// <param name="runtimeProtectionEventStore">运行时保护事件存储接口。</param>
    public GetRuntimeProtectionEventsQueryHandler(IRuntimeProtectionEventStore runtimeProtectionEventStore)
    {
        _runtimeProtectionEventStore = runtimeProtectionEventStore ?? throw new ArgumentNullException(nameof(runtimeProtectionEventStore));
    }

    /// <summary>
    /// 处理查询并返回运行时保护事件分页结果。
    /// </summary>
    /// <param name="query">查询对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>运行时保护事件分页结果。</returns>
    public Task<IResult<IPaginatedResult<RuntimeProtectionEventEntry>>> HandleAsync(GetRuntimeProtectionEventsQuery query, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        int page = query.Page > 0 ? query.Page : 1;
        int pageSize = query.PageSize > 0 ? query.PageSize : 10;
        RuntimeProtectionEventEntry[] filteredItems = _runtimeProtectionEventStore
            .GetAll()
            .Where(item => query.EventKind == null || item.Kind == query.EventKind.Value)
            .Where(item => string.IsNullOrWhiteSpace(query.ComponentName) || item.ComponentName.Contains(query.ComponentName, StringComparison.OrdinalIgnoreCase))
            .Where(item => string.IsNullOrWhiteSpace(query.EventModuleName) || (!string.IsNullOrWhiteSpace(item.ModuleName) && item.ModuleName.Contains(query.EventModuleName, StringComparison.OrdinalIgnoreCase)))
            .Where(item => query.FromUtc == null || item.OccurredAtUtc >= query.FromUtc.Value)
            .Where(item => query.ToUtc == null || item.OccurredAtUtc <= query.ToUtc.Value)
            .OrderByDescending(item => item.OccurredAtUtc)
            .ToArray();
        IPaginatedResult<RuntimeProtectionEventEntry> pagedResult = new PaginatedResult<RuntimeProtectionEventEntry>(
            filteredItems.Skip((page - 1) * pageSize).Take(pageSize).ToArray(),
            page - 1,
            pageSize,
            filteredItems.Length);
        IResult<IPaginatedResult<RuntimeProtectionEventEntry>> result = Result<IPaginatedResult<RuntimeProtectionEventEntry>>.Success(pagedResult);
        return Task.FromResult(result);
    }
}
