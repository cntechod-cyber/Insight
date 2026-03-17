using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 获取系统安全检测事件查询处理器。
/// </summary>
public sealed class GetSystemSecurityDetectionsQueryHandler : IQueryHandler<GetSystemSecurityDetectionsQuery, IReadOnlyCollection<SystemSecurityDetectionEntry>>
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
    public Task<IResult<IReadOnlyCollection<SystemSecurityDetectionEntry>>> HandleAsync(GetSystemSecurityDetectionsQuery query, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        IReadOnlyCollection<SystemSecurityDetectionEntry> items = _detectionStore.GetRecent(query.Limit, query.Detector);
        IResult<IReadOnlyCollection<SystemSecurityDetectionEntry>> result = Result<IReadOnlyCollection<SystemSecurityDetectionEntry>>.Success(items);
        return Task.FromResult(result);
    }
}
