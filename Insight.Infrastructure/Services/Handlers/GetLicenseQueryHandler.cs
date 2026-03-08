using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Infrastructure.Data;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 授权查询处理器。
/// </summary>
public sealed class GetLicenseQueryHandler : IQueryHandler<GetLicenseQuery, LicenseSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化授权查询处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public GetLicenseQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 处理授权查询并返回授权摘要。
    /// </summary>
    /// <param name="query">授权查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>授权查询结果。</returns>
    public async Task<IResult<LicenseSummary>> HandleAsync(GetLicenseQuery query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.LicenseKey))
        {
            return Result<LicenseSummary>.Fail("授权密钥不能为空。", "LICENSE_KEY_REQUIRED");
        }

        string normalizedKey = query.LicenseKey.Trim();
        var license = await _dbContext.Licenses
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.LicenseKey == normalizedKey, cancellationToken);
        if (license == null)
        {
            return Result<LicenseSummary>.Success(null);
        }

        LicenseSummary summary = new(
            license.Id,
            license.LicenseKey,
            license.Status.ToString(),
            license.ActivatedAt,
            license.ExpiresAt,
            license.HardwareFingerprint);
        return Result<LicenseSummary>.Success(summary);
    }
}
