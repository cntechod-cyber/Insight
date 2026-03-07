using Microsoft.AspNetCore.Mvc;
using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Shared.Results.Interfaces;
using Insight.Web.Models;

namespace Insight.Web.Controllers;

[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/system")]
[Route("api/system")]
/// <summary>
/// 系统相关 API 控制器。
/// </summary>
public class SystemController : ControllerBase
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
    /// 初始化系统控制器实例。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    public SystemController(ICommandBus commandBus, IQueryBus queryBus)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    /// <summary>
    /// 执行系统恢复操作。
    /// </summary>
    /// <param name="request">恢复请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>恢复结果。</returns>
    [HttpPost("recover")]
    public async Task<IActionResult> RecoverAsync([FromBody] RecoverSystemRequest request, CancellationToken cancellationToken)
    {
        RecoverSystemCommand command = new()
        {
            AdminKey = request.AdminKey,
            RecoveryToken = request.RecoveryToken,
            IdempotencyKey = request.IdempotencyKey,
            HardwareFingerprint = request.HardwareFingerprint
        };

        dynamic result = await _commandBus.SendAsync<RecoverSystemCommand, SystemRecoverResult>(command, cancellationToken);
        if (result is IResult<SystemRecoverResult> typedResult && typedResult.IsSuccess)
        {
            return Ok(ApiResponse.Ok(HttpContext.TraceIdentifier, typedResult.Value, "ok"));
        }

        string errorMessage = result is IResult<SystemRecoverResult> failedResult
            ? failedResult.ErrorMessage ?? "recover failed"
            : "recover failed";
        string? errorCode = result is IResult<SystemRecoverResult> failedCodeResult
            ? failedCodeResult.ErrorCode
            : null;

        return BadRequest(ApiResponse.Fail(HttpContext.TraceIdentifier, errorMessage, errorCode));
    }

    /// <summary>
    /// 查询系统状态摘要。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>系统状态摘要。</returns>
    [HttpGet("status")]
    public async Task<IActionResult> GetStatusAsync(CancellationToken cancellationToken)
    {
        SystemStatusSummary? summary = await _queryBus.SendAsync<GetSystemStatusQuery, SystemStatusSummary>(
            new GetSystemStatusQuery(),
            cancellationToken);

        return Ok(ApiResponse.Ok(HttpContext.TraceIdentifier, summary, "ok"));
    }
}
