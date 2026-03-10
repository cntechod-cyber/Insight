using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Controllers;

/// <summary>
/// 功能开关 API 控制器。
/// </summary>
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/feature-flags")]
[Route("api/feature-flags")]
/// <summary>
/// 类型定义。
/// </summary>
public class FeatureFlagController : ControllerBase
{
    /// <summary>
    /// 查询总线。
    /// </summary>
    private readonly IQueryBus _queryBus;

    /// <summary>
    /// 初始化功能开关控制器实例。
    /// </summary>
    /// <param name="queryBus">查询总线。</param>
    public FeatureFlagController(IQueryBus queryBus)
    {
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    /// <summary>
    /// 查询指定功能开关。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    [HttpGet("{flagName}")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> GetAsync([FromRoute] string flagName, CancellationToken cancellationToken)
    {
        GetFeatureFlagQuery query = flagName.ToGetFeatureFlagQuery();

        FeatureFlagValue? value = await _queryBus.SendAsync<GetFeatureFlagQuery, FeatureFlagValue>(query, cancellationToken);
        if (value == null)
        {
            return this.NotFoundApiResponse("feature flag not found", "FEATURE_FLAG_NOT_FOUND");
        }

        return this.OkApiResponse(value);
    }
}
