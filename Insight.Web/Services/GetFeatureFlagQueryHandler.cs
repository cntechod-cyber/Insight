using Insight.Application.Interfaces;
using Insight.Application.Queries;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Web.Services;

/// <summary>
/// 功能开关查询处理器。
/// </summary>
public class GetFeatureFlagQueryHandler : IQueryHandler<GetFeatureFlagQuery, FeatureFlagValue>
{
    /// <summary>
    /// 处理功能开关查询请求。
    /// </summary>
    /// <param name="query">查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    public Task<IResult<FeatureFlagValue>> HandleAsync(GetFeatureFlagQuery query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.FlagName))
        {
            return Task.FromResult<IResult<FeatureFlagValue>>(
                Result<FeatureFlagValue>.Fail("功能标识不能为空。", "FEATURE_FLAG_REQUIRED"));
        }

        string normalizedFlag = query.FlagName.Trim();
        bool enabled = normalizedFlag switch
        {
            "AuditOutboxWorker" => true,
            "StrictHardwareGuard" => true,
            "EnableLicenseActivation" => true,
            _ => false
        };

        FeatureFlagValue value = new(normalizedFlag, enabled, DateTime.UtcNow);
        return Task.FromResult<IResult<FeatureFlagValue>>(Result<FeatureFlagValue>.Success(value));
    }
}
