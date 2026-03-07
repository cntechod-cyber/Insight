using Microsoft.AspNetCore.Mvc;
using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Shared.Results.Interfaces;
using Insight.Web.Models;

namespace Insight.Web.Controllers;

/// <summary>
/// 授权相关 API 控制器。
/// </summary>
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/licenses")]
[Route("api/licenses")]
public class LicenseController : ControllerBase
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
    /// 初始化授权控制器实例。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    public LicenseController(ICommandBus commandBus, IQueryBus queryBus)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    /// <summary>
    /// 激活授权码。
    /// </summary>
    /// <param name="request">激活请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>激活结果。</returns>
    [HttpPost("activate")]
    public async Task<IActionResult> ActivateAsync([FromBody] ActivateLicenseRequest request, CancellationToken cancellationToken)
    {
        ActivateLicenseCommand command = new()
        {
            LicenseKey = request.LicenseKey,
            HardwareFingerprint = request.HardwareFingerprint,
            IdempotencyKey = request.IdempotencyKey
        };

        dynamic result = await _commandBus.SendAsync<ActivateLicenseCommand, LicenseActivationResult>(command, cancellationToken);
        if (result is IResult<LicenseActivationResult> typedResult && typedResult.IsSuccess)
        {
            return Ok(ApiResponse.Ok(HttpContext.TraceIdentifier, typedResult.Value, "ok"));
        }

        string errorMessage = result is IResult<LicenseActivationResult> failedResult
            ? failedResult.ErrorMessage ?? "activate failed"
            : "activate failed";
        string? errorCode = result is IResult<LicenseActivationResult> failedCodeResult
            ? failedCodeResult.ErrorCode
            : null;

        return BadRequest(ApiResponse.Fail(HttpContext.TraceIdentifier, errorMessage, errorCode));
    }

    /// <summary>
    /// 查询授权详情。
    /// </summary>
    /// <param name="licenseKey">授权密钥。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    [HttpGet("{licenseKey}")]
    public async Task<IActionResult> GetByKeyAsync([FromRoute] string licenseKey, CancellationToken cancellationToken)
    {
        GetLicenseQuery query = new()
        {
            LicenseKey = licenseKey
        };

        LicenseSummary? summary = await _queryBus.SendAsync<GetLicenseQuery, LicenseSummary>(query, cancellationToken);
        if (summary == null)
        {
            return NotFound(ApiResponse.Fail(HttpContext.TraceIdentifier, "license not found", "LICENSE_NOT_FOUND"));
        }

        return Ok(ApiResponse.Ok(HttpContext.TraceIdentifier, summary, "ok"));
    }
}
