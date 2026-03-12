using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Infrastructure.Data;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 系统状态查询处理器。
/// </summary>
public sealed class GetSystemStatusQueryHandler : IQueryHandler<GetSystemStatusQuery, SystemStatusSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化系统状态查询处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public GetSystemStatusQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 处理系统状态查询并返回统计摘要。
    /// </summary>
    /// <param name="query">系统状态查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>系统状态查询结果。</returns>
    public async Task<IResult<SystemStatusSummary>> HandleAsync(GetSystemStatusQuery query, CancellationToken cancellationToken = default)
    {
        int licenseCount = await _dbContext.Licenses.AsNoTracking().CountAsync(cancellationToken);
        int hardwareProfileCount = await _dbContext.HardwareProfiles.AsNoTracking().CountAsync(cancellationToken);
        int adminKeyCount = await _dbContext.AdminKeys.AsNoTracking().CountAsync(cancellationToken);
        int recoveryTokenCount = await _dbContext.RecoveryTokens.AsNoTracking().CountAsync(cancellationToken);

        SystemStatusSummary summary = new(
            licenseCount,
            hardwareProfileCount,
            adminKeyCount,
            recoveryTokenCount,
            global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow);
        return Result<SystemStatusSummary>.Success(summary);
    }
}
