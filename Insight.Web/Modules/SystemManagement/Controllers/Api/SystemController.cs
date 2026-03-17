using Insight.Application.Modules.SystemManagement.Commands;
using Insight.Application.Core.Models;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Models.Enums;
using Insight.Shared.Pagination.Interfaces;
using Insight.Web.Core.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Modules.SystemManagement.Controllers.Api;

/// <summary>
/// 系统相关 API 控制器。
/// </summary>
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/system")]
[Route("api/system")]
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
    [AllowAnonymous]
    [HttpPost("recover")]
    public async Task<IActionResult> RecoverAsync([FromBody] RecoverSystemRequest request, CancellationToken cancellationToken)
    {
        RecoverSystemCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<RecoverSystemCommand, SystemRecoverResult>(command, cancellationToken);
        return this.ToCommandActionResult<SystemRecoverResult>(result, "recover failed");
    }

    /// <summary>
    /// 查询系统保护模式快照。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>系统保护模式快照。</returns>
    [HttpGet("protection-mode")]
    public async Task<IActionResult> GetProtectionModeAsync(CancellationToken cancellationToken)
    {
        SystemProtectionStateSnapshot? snapshot = await _queryBus.SendAsync<GetSystemProtectionStateQuery, SystemProtectionStateSnapshot>(
            new GetSystemProtectionStateQuery(),
            cancellationToken);
        return this.OkApiResponse(snapshot);
    }

    /// <summary>
    /// 查询系统保护模式历史。
    /// </summary>
    /// <param name="limit">返回条数上限。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>系统保护模式历史。</returns>
    [HttpGet("protection-history")]
    public async Task<IActionResult> GetProtectionHistoryAsync([FromQuery] int limit = 20, CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<SystemProtectionHistoryEntry>? history = await _queryBus.SendAsync<GetSystemProtectionHistoryQuery, IReadOnlyCollection<SystemProtectionHistoryEntry>>(
            new GetSystemProtectionHistoryQuery { Limit = limit },
            cancellationToken);
        return this.OkApiResponse(history);
    }

    /// <summary>
    /// 查询运行时保护总览快照。
    /// </summary>
    /// <param name="eventLimit">最近事件数量上限。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>运行时保护总览。</returns>
    [HttpGet("runtime-protection-overview")]
    public async Task<IActionResult> GetRuntimeProtectionOverviewAsync([FromQuery] GetRuntimeProtectionOverviewQuery query, CancellationToken cancellationToken = default)
    {
        RuntimeProtectionOverview? overview = await _queryBus.SendAsync<GetRuntimeProtectionOverviewQuery, RuntimeProtectionOverview>(query, cancellationToken);
        return this.OkApiResponse(overview);
    }

    /// <summary>
    /// 查询运行时保护事件分页列表。
    /// </summary>
    /// <param name="query">查询条件。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>运行时保护事件分页结果。</returns>
    [HttpGet("runtime-protection-events")]
    public async Task<IActionResult> GetRuntimeProtectionEventsAsync([FromQuery] GetRuntimeProtectionEventsQuery query, CancellationToken cancellationToken = default)
    {
        IPaginatedResult<RuntimeProtectionEventEntry>? events = await _queryBus.SendAsync<GetRuntimeProtectionEventsQuery, IPaginatedResult<RuntimeProtectionEventEntry>>(query, cancellationToken);
        return this.OkApiResponse(events);
    }

    /// <summary>
    /// 查询最近的系统安全检测事件。
    /// </summary>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="detector">检测器筛选条件。</param>
    /// <param name="fromUtc">检测开始时间（UTC）。</param>
    /// <param name="toUtc">检测结束时间（UTC）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>系统安全检测事件分页结果。</returns>
    [HttpGet("security-detections")]
    public async Task<IActionResult> GetSecurityDetectionsAsync([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? detector = null, [FromQuery] DateTime? fromUtc = null, [FromQuery] DateTime? toUtc = null, CancellationToken cancellationToken = default)
    {
        IPaginatedResult<SystemSecurityDetectionEntry>? detections = await _queryBus.SendAsync<GetSystemSecurityDetectionsQuery, IPaginatedResult<SystemSecurityDetectionEntry>>(
            new GetSystemSecurityDetectionsQuery
            {
                Page = page,
                PageSize = pageSize,
                Detector = detector,
                FromUtc = fromUtc,
                ToUtc = toUtc
            },
            cancellationToken);
        return this.OkApiResponse(detections);
    }

    /// <summary>
    /// 查询系统完整性策略。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>系统完整性策略快照。</returns>
    [HttpGet("integrity-policy")]
    public async Task<IActionResult> GetIntegrityPolicyAsync(CancellationToken cancellationToken = default)
    {
        SystemIntegrityPolicySnapshot? snapshot = await _queryBus.SendAsync<GetSystemIntegrityPolicyQuery, SystemIntegrityPolicySnapshot>(
            new GetSystemIntegrityPolicyQuery(),
            cancellationToken);
        return this.OkApiResponse(snapshot);
    }

    /// <summary>
    /// 更新系统完整性策略。
    /// </summary>
    /// <param name="command">更新命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新后的系统完整性策略。</returns>
    [HttpPut("integrity-policy")]
    public async Task<IActionResult> UpdateIntegrityPolicyAsync([FromBody] UpdateSystemIntegrityPolicyCommand command, CancellationToken cancellationToken = default)
    {
        object result = await _commandBus.SendAsync<UpdateSystemIntegrityPolicyCommand, SystemIntegrityPolicySnapshot>(command, cancellationToken);
        return this.ToCommandActionResult<SystemIntegrityPolicySnapshot>(result, "update integrity policy failed");
    }

    /// <summary>
    /// 查询系统完整性策略审计记录。
    /// </summary>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>完整性策略审计记录分页结果。</returns>
    [HttpGet("integrity-policy/audits")]
    public async Task<IActionResult> GetIntegrityPolicyAuditsAsync([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        IPaginatedResult<SystemIntegrityPolicyAuditEntry>? audits = await _queryBus.SendAsync<GetSystemIntegrityPolicyAuditsQuery, IPaginatedResult<SystemIntegrityPolicyAuditEntry>>(
            new GetSystemIntegrityPolicyAuditsQuery { Page = page, PageSize = pageSize },
            cancellationToken);
        return this.OkApiResponse(audits);
    }

    /// <summary>
    /// 查询入侵检测策略。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>入侵检测策略快照。</returns>
    [HttpGet("intrusion-policy")]
    public async Task<IActionResult> GetIntrusionPolicyAsync(CancellationToken cancellationToken = default)
    {
        IntrusionDetectionPolicySnapshot? snapshot = await _queryBus.SendAsync<GetIntrusionDetectionPolicyQuery, IntrusionDetectionPolicySnapshot>(
            new GetIntrusionDetectionPolicyQuery(),
            cancellationToken);
        return this.OkApiResponse(snapshot);
    }

    /// <summary>
    /// 更新入侵检测策略。
    /// </summary>
    /// <param name="command">更新命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新后的入侵检测策略。</returns>
    [HttpPut("intrusion-policy")]
    public async Task<IActionResult> UpdateIntrusionPolicyAsync([FromBody] UpdateIntrusionDetectionPolicyCommand command, CancellationToken cancellationToken = default)
    {
        object result = await _commandBus.SendAsync<UpdateIntrusionDetectionPolicyCommand, IntrusionDetectionPolicySnapshot>(command, cancellationToken);
        return this.ToCommandActionResult<IntrusionDetectionPolicySnapshot>(result, "update intrusion policy failed");
    }

    /// <summary>
    /// 切换到紧急锁定模式。
    /// </summary>
    /// <param name="request">保护模式请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>切换结果。</returns>
    [HttpPost("emergency-lock")]
    public async Task<IActionResult> EmergencyLockAsync([FromBody] SystemProtectionModeRequest request, CancellationToken cancellationToken)
    {
        SetSystemProtectionModeCommand command = BuildProtectionModeCommand(request, SystemProtectionMode.EmergencyLocked);
        object result = await _commandBus.SendAsync<SetSystemProtectionModeCommand, SystemProtectionModeResult>(command, cancellationToken);
        return this.ToCommandActionResult<SystemProtectionModeResult>(result, "emergency lock failed");
    }

    /// <summary>
    /// 切换到只读降级模式。
    /// </summary>
    /// <param name="request">保护模式请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>切换结果。</returns>
    [HttpPost("degrade-readonly")]
    public async Task<IActionResult> DegradeReadOnlyAsync([FromBody] SystemProtectionModeRequest request, CancellationToken cancellationToken)
    {
        SetSystemProtectionModeCommand command = BuildProtectionModeCommand(request, SystemProtectionMode.ReadOnlyDegraded);
        object result = await _commandBus.SendAsync<SetSystemProtectionModeCommand, SystemProtectionModeResult>(command, cancellationToken);
        return this.ToCommandActionResult<SystemProtectionModeResult>(result, "degrade readonly failed");
    }

    /// <summary>
    /// 切换到恢复模式。
    /// </summary>
    /// <param name="request">保护模式请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>切换结果。</returns>
    [HttpPost("recovery-mode")]
    public async Task<IActionResult> RecoveryModeAsync([FromBody] SystemProtectionModeRequest request, CancellationToken cancellationToken)
    {
        SetSystemProtectionModeCommand command = BuildProtectionModeCommand(request, SystemProtectionMode.Recovery);
        object result = await _commandBus.SendAsync<SetSystemProtectionModeCommand, SystemProtectionModeResult>(command, cancellationToken);
        return this.ToCommandActionResult<SystemProtectionModeResult>(result, "recovery mode failed");
    }

    /// <summary>
    /// 切换到回滚模式。
    /// </summary>
    /// <param name="request">保护模式请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>切换结果。</returns>
    [HttpPost("rollback")]
    public async Task<IActionResult> RollbackAsync([FromBody] SystemProtectionModeRequest request, CancellationToken cancellationToken)
    {
        SetSystemProtectionModeCommand command = BuildProtectionModeCommand(request, SystemProtectionMode.Rollback);
        object result = await _commandBus.SendAsync<SetSystemProtectionModeCommand, SystemProtectionModeResult>(command, cancellationToken);
        return this.ToCommandActionResult<SystemProtectionModeResult>(result, "rollback failed");
    }

    /// <summary>
    /// 切换到正常模式。
    /// </summary>
    /// <param name="request">保护模式请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>切换结果。</returns>
    [HttpPost("normal-mode")]
    public async Task<IActionResult> NormalModeAsync([FromBody] SystemProtectionModeRequest request, CancellationToken cancellationToken)
    {
        SetSystemProtectionModeCommand command = BuildProtectionModeCommand(request, SystemProtectionMode.Normal);
        object result = await _commandBus.SendAsync<SetSystemProtectionModeCommand, SystemProtectionModeResult>(command, cancellationToken);
        return this.ToCommandActionResult<SystemProtectionModeResult>(result, "normal mode failed");
    }

    /// <summary>
    /// 构建保护模式切换命令。
    /// </summary>
    /// <param name="request">保护模式请求。</param>
    /// <param name="mode">目标保护模式。</param>
    /// <returns>保护模式切换命令。</returns>
    private static SetSystemProtectionModeCommand BuildProtectionModeCommand(SystemProtectionModeRequest request, SystemProtectionMode mode)
    {
        SetSystemProtectionModeCommand baseCommand = request.ToCommand();
        return new SetSystemProtectionModeCommand
        {
            Mode = mode,
            Reason = baseCommand.Reason,
            ChangedBy = baseCommand.ChangedBy
        };
    }
}
