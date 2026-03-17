using Insight.Application.Modules.FeatureFlags.Commands;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Modules.FeatureFlags.Queries;
using Insight.Web.Core.Extensions;
using Insight.Web.Modules.FeatureFlags.Requests;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Modules.FeatureFlags.Controllers.Api;

/// <summary>
/// 功能开关管理 API 控制器。
/// </summary>
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/feature-flags")]
[Route("api/feature-flags")]
public sealed class FeatureFlagController : ControllerBase
{
    /// <summary>
    /// 命令总线。
    /// </summary>
    private readonly ICommandBus _commandBus;

    /// <summary>
    /// 查询总线。
    /// </summary>
    private readonly IQueryBus _queryBus;

    /// <summary>
    /// 初始化功能开关控制器实例。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    public FeatureFlagController(ICommandBus commandBus, IQueryBus queryBus)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    /// <summary>
    /// 查询全部功能开关列表。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>功能开关列表。</returns>
    [HttpGet]
    public async Task<IActionResult> GetListAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<FeatureFlagValue>? values = await _queryBus.SendAsync<GetFeatureFlagsQuery, IReadOnlyList<FeatureFlagValue>>(
            new GetFeatureFlagsQuery(),
            cancellationToken);
        return this.OkApiResponse(values);
    }

    /// <summary>
    /// 查询指定功能开关。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    [HttpGet("{flagName}")]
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

    /// <summary>
    /// 创建功能开关。
    /// </summary>
    /// <param name="request">创建请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>创建结果。</returns>
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] CreateFeatureFlagRequest request, CancellationToken cancellationToken)
    {
        CreateFeatureFlagCommand command = new()
        {
            FlagName = request.FlagName,
            Enabled = request.Enabled
        };
        object result = await _commandBus.SendAsync<CreateFeatureFlagCommand, FeatureFlagValue>(command, cancellationToken);
        return this.ToCommandActionResult<FeatureFlagValue>(result, "create feature flag failed");
    }

    /// <summary>
    /// 更新功能开关。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="request">更新请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新结果。</returns>
    [HttpPut("{flagName}")]
    public async Task<IActionResult> UpdateAsync([FromRoute] string flagName, [FromBody] UpdateFeatureFlagRequest request, CancellationToken cancellationToken)
    {
        UpdateFeatureFlagCommand command = new()
        {
            FlagName = flagName,
            Enabled = request.Enabled
        };
        object result = await _commandBus.SendAsync<UpdateFeatureFlagCommand, FeatureFlagValue>(command, cancellationToken);
        return this.ToCommandActionResult<FeatureFlagValue>(result, "update feature flag failed");
    }

    /// <summary>
    /// 删除功能开关。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除结果。</returns>
    [HttpDelete("{flagName}")]
    public async Task<IActionResult> DeleteAsync([FromRoute] string flagName, CancellationToken cancellationToken)
    {
        DeleteFeatureFlagCommand command = new()
        {
            FlagName = flagName
        };
        object result = await _commandBus.SendAsync<DeleteFeatureFlagCommand, bool>(command, cancellationToken);
        return this.ToCommandActionResult<bool>(result, "delete feature flag failed");
    }
}
