using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Models.Enums;
using Insight.Web.Extensions;
using Insight.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Controllers.Api;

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
    /// 看门狗状态存储接口。
    /// </summary>
    private readonly IHardwareWatchdogStatusStore _watchdogStatusStore;

    /// <summary>
    /// 初始化系统控制器实例。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    public SystemController(ICommandBus commandBus, IQueryBus queryBus, IHardwareWatchdogStatusStore watchdogStatusStore)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
        _watchdogStatusStore = watchdogStatusStore ?? throw new ArgumentNullException(nameof(watchdogStatusStore));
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

        return this.OkApiResponse(summary);
    }

    /// <summary>
    /// 查询硬件看门狗状态。
    /// </summary>
    /// <returns>看门狗状态快照。</returns>
    [HttpGet("watchdog/status")]
    public IActionResult GetWatchdogStatus()
    {
        HardwareWatchdogStatusSnapshot snapshot = _watchdogStatusStore.GetCurrent();
        return this.OkApiResponse(snapshot);
    }

    /// <summary>
    /// 查询服务器硬件状态和完整性结果。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>服务器硬件状态详情。</returns>
    [HttpGet("hardware/status")]
    public async Task<IActionResult> GetHardwareStatusAsync(CancellationToken cancellationToken)
    {
        ServerHardwareStatusDto? summary = await _queryBus.SendAsync<GetServerHardwareStatusQuery, ServerHardwareStatusDto>(
            new GetServerHardwareStatusQuery(),
            cancellationToken);
        return this.OkApiResponse(summary);
    }

    /// <summary>
    /// 查询服务器硬件指纹。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>服务器硬件指纹。</returns>
    [HttpGet("hardware/fingerprint")]
    public async Task<IActionResult> GetHardwareFingerprintAsync(CancellationToken cancellationToken)
    {
        ServerHardwareStatusDto? summary = await _queryBus.SendAsync<GetServerHardwareStatusQuery, ServerHardwareStatusDto>(
            new GetServerHardwareStatusQuery(),
            cancellationToken);
        return this.OkApiResponse(new { fingerprint = summary?.HardwareFingerprint ?? string.Empty });
    }

    /// <summary>
    /// 查询服务器硬件基线。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>服务器硬件基线。</returns>
    [HttpGet("hardware/baseline")]
    public async Task<IActionResult> GetHardwareBaselineAsync(CancellationToken cancellationToken)
    {
        ServerHardwareBaselineDto? baseline = await _queryBus.SendAsync<GetServerHardwareBaselineQuery, ServerHardwareBaselineDto>(
            new GetServerHardwareBaselineQuery(),
            cancellationToken);
        return this.OkApiResponse(baseline);
    }

    /// <summary>
    /// 重建服务器硬件基线。
    /// </summary>
    /// <param name="request">重建请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>重建后的基线信息。</returns>
    [HttpPost("hardware/baseline/rebuild")]
    public async Task<IActionResult> RebuildHardwareBaselineAsync([FromBody] RebuildServerHardwareBaselineRequest request, CancellationToken cancellationToken)
    {
        RebuildServerHardwareBaselineCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<RebuildServerHardwareBaselineCommand, ServerHardwareBaselineDto>(command, cancellationToken);
        return this.ToCommandActionResult<ServerHardwareBaselineDto>(result, "rebuild hardware baseline failed");
    }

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
    /// 查询硬件保护设置。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>硬件保护设置。</returns>
    [HttpGet("hardware-protection-settings")]
    public async Task<IActionResult> GetHardwareProtectionSettingsAsync(CancellationToken cancellationToken)
    {
        HardwareProtectionSettingsSnapshot? settings = await _queryBus.SendAsync<GetHardwareProtectionSettingsQuery, HardwareProtectionSettingsSnapshot>(
            new GetHardwareProtectionSettingsQuery(),
            cancellationToken);
        return this.OkApiResponse(settings);
    }

    /// <summary>
    /// 更新硬件保护设置。
    /// </summary>
    /// <param name="request">更新请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新后的硬件保护设置。</returns>
    [HttpPost("hardware-protection-settings")]
    public async Task<IActionResult> UpdateHardwareProtectionSettingsAsync([FromBody] UpdateHardwareProtectionSettingsRequest request, CancellationToken cancellationToken)
    {
        UpdateHardwareProtectionSettingsCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<UpdateHardwareProtectionSettingsCommand, HardwareProtectionSettingsSnapshot>(command, cancellationToken);
        return this.ToCommandActionResult<HardwareProtectionSettingsSnapshot>(result, "update hardware protection settings failed");
    }

    /// <summary>
    /// 执行一次运行期文件完整性校验。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>文件完整性状态。</returns>
    [HttpGet("file-integrity/status")]
    public async Task<IActionResult> GetFileIntegrityStatusAsync(CancellationToken cancellationToken)
    {
        FileIntegrityStatusDto? status = await _queryBus.SendAsync<GetFileIntegrityStatusQuery, FileIntegrityStatusDto>(
            new GetFileIntegrityStatusQuery(),
            cancellationToken);
        return this.OkApiResponse(status);
    }

    [HttpPost("emergency-lock")]
    public async Task<IActionResult> EmergencyLockAsync([FromBody] SystemProtectionModeRequest request, CancellationToken cancellationToken)
    {
        SetSystemProtectionModeCommand command = BuildProtectionModeCommand(request, SystemProtectionMode.EmergencyLocked);
        object result = await _commandBus.SendAsync<SetSystemProtectionModeCommand, SystemProtectionModeResult>(command, cancellationToken);
        return this.ToCommandActionResult<SystemProtectionModeResult>(result, "emergency lock failed");
    }

    [HttpPost("degrade-readonly")]
    public async Task<IActionResult> DegradeReadOnlyAsync([FromBody] SystemProtectionModeRequest request, CancellationToken cancellationToken)
    {
        SetSystemProtectionModeCommand command = BuildProtectionModeCommand(request, SystemProtectionMode.ReadOnlyDegraded);
        object result = await _commandBus.SendAsync<SetSystemProtectionModeCommand, SystemProtectionModeResult>(command, cancellationToken);
        return this.ToCommandActionResult<SystemProtectionModeResult>(result, "degrade readonly failed");
    }

    [HttpPost("recovery-mode")]
    public async Task<IActionResult> RecoveryModeAsync([FromBody] SystemProtectionModeRequest request, CancellationToken cancellationToken)
    {
        SetSystemProtectionModeCommand command = BuildProtectionModeCommand(request, SystemProtectionMode.Recovery);
        object result = await _commandBus.SendAsync<SetSystemProtectionModeCommand, SystemProtectionModeResult>(command, cancellationToken);
        return this.ToCommandActionResult<SystemProtectionModeResult>(result, "recovery mode failed");
    }

    [HttpPost("rollback")]
    public async Task<IActionResult> RollbackAsync([FromBody] SystemProtectionModeRequest request, CancellationToken cancellationToken)
    {
        SetSystemProtectionModeCommand command = BuildProtectionModeCommand(request, SystemProtectionMode.Rollback);
        object result = await _commandBus.SendAsync<SetSystemProtectionModeCommand, SystemProtectionModeResult>(command, cancellationToken);
        return this.ToCommandActionResult<SystemProtectionModeResult>(result, "rollback failed");
    }

    [HttpPost("normal-mode")]
    public async Task<IActionResult> NormalModeAsync([FromBody] SystemProtectionModeRequest request, CancellationToken cancellationToken)
    {
        SetSystemProtectionModeCommand command = BuildProtectionModeCommand(request, SystemProtectionMode.Normal);
        object result = await _commandBus.SendAsync<SetSystemProtectionModeCommand, SystemProtectionModeResult>(command, cancellationToken);
        return this.ToCommandActionResult<SystemProtectionModeResult>(result, "normal mode failed");
    }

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
