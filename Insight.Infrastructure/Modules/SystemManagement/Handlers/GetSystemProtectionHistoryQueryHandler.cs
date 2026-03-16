using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Core.Messaging.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 获取系统保护状态历史查询处理器。
/// </summary>
public sealed class GetSystemProtectionHistoryQueryHandler : IQueryHandler<GetSystemProtectionHistoryQuery, IReadOnlyCollection<SystemProtectionHistoryEntry>>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化查询处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public GetSystemProtectionHistoryQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 处理查询并返回系统保护状态历史。
    /// </summary>
    /// <param name="query">查询对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>系统保护状态历史列表。</returns>
    public async Task<IResult<IReadOnlyCollection<SystemProtectionHistoryEntry>>> HandleAsync(GetSystemProtectionHistoryQuery query, CancellationToken cancellationToken = default)
    {
        int limit = Math.Clamp(query.Limit, 1, 100);
        List<SystemProtectionHistoryEntry> items = await _dbContext.SystemProtectionStateHistories
            .AsNoTracking()
            .OrderByDescending(item => item.ChangedAtUtc)
            .Take(limit)
            .Select(item => new SystemProtectionHistoryEntry(item.Mode, item.Reason, item.ChangedBy, item.ChangedAtUtc))
            .ToListAsync(cancellationToken);
        return Result<IReadOnlyCollection<SystemProtectionHistoryEntry>>.Success(items);
    }
}


