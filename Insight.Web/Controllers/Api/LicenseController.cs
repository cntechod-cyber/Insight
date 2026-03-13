using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Models.Enums;
using Insight.Web.Extensions;
using Insight.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Insight.Infrastructure.Options;

namespace Insight.Web.Controllers.Api;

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
    /// 许可证证书配置。
    /// </summary>
    private readonly LicenseCertificateOptions _certificateOptions;
    /// <summary>
    /// 许可证授权能力配置。
    /// </summary>
    private readonly LicenseEntitlementOptions _entitlementOptions;

    /// <summary>
    /// 初始化授权控制器实例。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    public LicenseController(
        ICommandBus commandBus,
        IQueryBus queryBus,
        IOptions<LicenseCertificateOptions> certificateOptions,
        IOptions<LicenseEntitlementOptions> entitlementOptions)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
        _certificateOptions = certificateOptions?.Value ?? throw new ArgumentNullException(nameof(certificateOptions));
        _entitlementOptions = entitlementOptions?.Value ?? throw new ArgumentNullException(nameof(entitlementOptions));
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
        ActivateLicenseCommand command = request.ToCommand();

        object result = await _commandBus.SendAsync<ActivateLicenseCommand, LicenseActivationResult>(command, cancellationToken);
        return this.ToCommandActionResult<LicenseActivationResult>(result, "activate failed");
    }

    /// <summary>
    /// 查询许可证治理策略。
    /// </summary>
    /// <returns>许可证治理快照。</returns>
    [HttpGet("governance")]
    public IActionResult GetGovernance()
    {
        string publicKeySource = !string.IsNullOrWhiteSpace(_certificateOptions.PublicKeyPemFilePath)
            ? "PemFile"
            : !string.IsNullOrWhiteSpace(_certificateOptions.PublicKeyPem)
                ? "InlinePem"
                : "Unconfigured";

        LicenseGovernanceSnapshot snapshot = new()
        {
            CertificateValidationEnabled = _certificateOptions.Enabled,
            RequireSignedCertificate = _certificateOptions.RequireSignedCertificate,
            PublicKeyConfigured = publicKeySource != "Unconfigured",
            PublicKeySource = publicKeySource,
            GovernedDimensions = new[]
            {
                "业务授权周期",
                "授权模块",
                "授权功能特性",
                "在线人数上限",
                "并发会话上限",
                "日请求额度",
                "允许运行节点数"
            },
            ExemptPermissionPrefixes = _entitlementOptions.ExemptPermissionPrefixes,
            ExemptPermissions = _entitlementOptions.ExemptPermissions,
            ActivationSteps = new[]
            {
                "开发商离线使用 LicenseSigner 生成 signed-license.json。",
                "signed-license.json 内部包含 certificatePayload 与 certificateSignature。",
                "导入时先解析出 licenseKey、certificatePayload、certificateSignature。",
                "激活接口验签并把声明落到业务许可证限制项。"
            }
        };

        return this.OkApiResponse(snapshot);
    }

    /// <summary>
    /// 获取当前服务器的硬件指纹。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>服务器硬件指纹。</returns>
    [HttpGet("server/hardware-fingerprint")]
    public async Task<IActionResult> GetServerHardwareFingerprintAsync(CancellationToken cancellationToken)
    {
        var query = new GetServerHardwareStatusQuery();
        var result = await _queryBus.SendAsync<GetServerHardwareStatusQuery, ServerHardwareStatusDto>(query, cancellationToken);

        if (result == null)
        {
            return this.BadRequestApiResponse("无法获取服务器硬件信息。", "SERVER_HARDWARE_DETECTION_FAILED");
        }

        return this.OkApiResponse(new { fingerprint = result.HardwareFingerprint });
    }

    /// <summary>
    /// 获取服务器硬件状态和完整性信息。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>服务器硬件状态详情。</returns>
    [HttpGet("server/status")]
    public async Task<IActionResult> GetServerHardwareStatusAsync(CancellationToken cancellationToken)
    {
        var query = new GetServerHardwareStatusQuery();
        var result = await _queryBus.SendAsync<GetServerHardwareStatusQuery, ServerHardwareStatusDto>(query, cancellationToken);

        if (result == null)
        {
            return this.BadRequestApiResponse("无法获取服务器硬件信息。", "SERVER_HARDWARE_DETECTION_FAILED");
        }

        return this.OkApiResponse(result);
    }

    /// <summary>
    /// 获取服务器硬件基线。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>服务器硬件基线。</returns>
    [HttpGet("server/baseline")]
    public async Task<IActionResult> GetServerHardwareBaselineAsync(CancellationToken cancellationToken)
    {
        ServerHardwareBaselineDto? result = await _queryBus.SendAsync<GetServerHardwareBaselineQuery, ServerHardwareBaselineDto>(
            new GetServerHardwareBaselineQuery(),
            cancellationToken);
        return this.OkApiResponse(result);
    }

    /// <summary>
    /// 重建服务器硬件基线。
    /// </summary>
    /// <param name="request">重建请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>重建后的基线信息。</returns>
    [HttpPost("server/baseline/rebuild")]
    public async Task<IActionResult> RebuildServerHardwareBaselineAsync([FromBody] RebuildServerHardwareBaselineRequest request, CancellationToken cancellationToken)
    {
        RebuildServerHardwareBaselineCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<RebuildServerHardwareBaselineCommand, ServerHardwareBaselineDto>(command, cancellationToken);
        return this.ToCommandActionResult<ServerHardwareBaselineDto>(result, "rebuild server hardware baseline failed");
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
        GetLicenseQuery query = licenseKey.ToGetLicenseQuery();

        LicenseSummary? summary = await _queryBus.SendAsync<GetLicenseQuery, LicenseSummary>(query, cancellationToken);
        if (summary == null)
        {
            return this.NotFoundApiResponse("license not found", "LICENSE_NOT_FOUND");
        }

        return this.OkApiResponse(summary);
    }

    /// <summary>
    /// 降级授权（从 Active 改为 Expired）。
    /// </summary>
    /// <param name="licenseKey">授权密钥。</param>
    /// <param name="request">改变状态请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>操作结果。</returns>
    [HttpPost("{licenseKey}/downgrade")]
    public async Task<IActionResult> DowngradeLicenseAsync(
        [FromRoute] string licenseKey,
        [FromBody] ChangeLicenseStatusRequest request,
        CancellationToken cancellationToken)
    {
        request.Operation = LicenseStatusChangeOperation.Downgrade;
        var command = request.ToCommand(licenseKey);

        var result = await _commandBus.SendAsync<ChangeLicenseStatusCommand, ChangeLicenseStatusResult>(command, cancellationToken);
        return this.ToCommandActionResult<ChangeLicenseStatusResult>((object)result, "downgrade failed");
    }

    /// <summary>
    /// 锁定授权（吊销授权）。
    /// </summary>
    /// <param name="licenseKey">授权密钥。</param>
    /// <param name="request">改变状态请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>操作结果。</returns>
    [HttpPost("{licenseKey}/lock")]
    public async Task<IActionResult> LockLicenseAsync(
        [FromRoute] string licenseKey,
        [FromBody] ChangeLicenseStatusRequest request,
        CancellationToken cancellationToken)
    {
        request.Operation = LicenseStatusChangeOperation.Lock;
        var command = request.ToCommand(licenseKey);

        var result = await _commandBus.SendAsync<ChangeLicenseStatusCommand, ChangeLicenseStatusResult>(command, cancellationToken);
        return this.ToCommandActionResult<ChangeLicenseStatusResult>((object)result, "lock failed");
    }

    /// <summary>
    /// 恢复授权（从 Revoked 恢复为 Active）。
    /// </summary>
    /// <param name="licenseKey">授权密钥。</param>
    /// <param name="request">改变状态请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>操作结果。</returns>
    [HttpPost("{licenseKey}/restore")]
    public async Task<IActionResult> RestoreLicenseAsync(
        [FromRoute] string licenseKey,
        [FromBody] ChangeLicenseStatusRequest request,
        CancellationToken cancellationToken)
    {
        request.Operation = LicenseStatusChangeOperation.Restore;
        var command = request.ToCommand(licenseKey);

        var result = await _commandBus.SendAsync<ChangeLicenseStatusCommand, ChangeLicenseStatusResult>(command, cancellationToken);
        return this.ToCommandActionResult<ChangeLicenseStatusResult>((object)result, "restore failed");
    }

    /// <summary>
    /// 续期授权（延长过期时间）。
    /// </summary>
    /// <param name="licenseKey">授权密钥。</param>
    /// <param name="request">改变状态请求（包含续期天数）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>操作结果。</returns>
    [HttpPost("{licenseKey}/renew")]
    public async Task<IActionResult> RenewLicenseAsync(
        [FromRoute] string licenseKey,
        [FromBody] ChangeLicenseStatusRequest request,
        CancellationToken cancellationToken)
    {
        request.Operation = LicenseStatusChangeOperation.Renew;
        var command = request.ToCommand(licenseKey);

        var result = await _commandBus.SendAsync<ChangeLicenseStatusCommand, ChangeLicenseStatusResult>(command, cancellationToken);
        return this.ToCommandActionResult<ChangeLicenseStatusResult>((object)result, "renew failed");
    }

    /// <summary>
    /// 暂停授权（临时禁用但可恢复）。
    /// </summary>
    /// <param name="licenseKey">授权密钥。</param>
    /// <param name="request">改变状态请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>操作结果。</returns>
    [HttpPost("{licenseKey}/suspend")]
    public async Task<IActionResult> SuspendLicenseAsync(
        [FromRoute] string licenseKey,
        [FromBody] ChangeLicenseStatusRequest request,
        CancellationToken cancellationToken)
    {
        request.Operation = LicenseStatusChangeOperation.Suspend;
        var command = request.ToCommand(licenseKey);

        var result = await _commandBus.SendAsync<ChangeLicenseStatusCommand, ChangeLicenseStatusResult>(command, cancellationToken);
        return this.ToCommandActionResult<ChangeLicenseStatusResult>((object)result, "suspend failed");
    }
}
