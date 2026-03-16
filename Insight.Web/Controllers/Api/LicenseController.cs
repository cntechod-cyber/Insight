using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Application.Services;
using Insight.Models.Enums;
using Insight.Web.Extensions;
using Insight.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Insight.Infrastructure.Options;
using System.Text;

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
    /// 开发商签发服务客户端。
    /// </summary>
    private readonly ILicenseIssuerClient? _licenseIssuerClient;
    /// <summary>
    /// 服务器硬件检测器。
    /// </summary>
    private readonly IServerHardwareDetector? _hardwareDetector;
    /// <summary>
    /// 许可证证书验签器。
    /// </summary>
    private readonly ILicenseCertificateVerifier? _certificateVerifier;
    /// <summary>
    /// 许可证令牌解密配置。
    /// </summary>
    private readonly LicenseTokenProtectionOptions _tokenProtectionOptions;

    /// <summary>
    /// 初始化授权控制器实例。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    public LicenseController(
        ICommandBus commandBus,
        IQueryBus queryBus,
        IOptions<LicenseCertificateOptions> certificateOptions,
        IOptions<LicenseEntitlementOptions> entitlementOptions,
        ILicenseIssuerClient? licenseIssuerClient = null,
        IServerHardwareDetector? hardwareDetector = null,
        ILicenseCertificateVerifier? certificateVerifier = null,
        IOptions<LicenseTokenProtectionOptions>? tokenProtectionOptions = null)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
        _certificateOptions = certificateOptions?.Value ?? throw new ArgumentNullException(nameof(certificateOptions));
        _entitlementOptions = entitlementOptions?.Value ?? throw new ArgumentNullException(nameof(entitlementOptions));
        _licenseIssuerClient = licenseIssuerClient;
        _hardwareDetector = hardwareDetector;
        _certificateVerifier = certificateVerifier;
        _tokenProtectionOptions = tokenProtectionOptions?.Value ?? new LicenseTokenProtectionOptions();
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
                "开发商签发服务在线生成签名证书，并包装成加密 LicenseToken。",
                "业务系统使用内置解密私钥解开 LicenseToken，得到证书载荷与签名。",
                "激活接口对证书进行公钥验签，并核对 licenseKey 与到期时间。",
                "激活成功后把许可证声明落到业务许可证限制项，并进入外部授权心跳。"
            }
        };

        return this.OkApiResponse(snapshot);
    }

    /// <summary>
    /// 服务器端解密并预览许可证令牌。
    /// </summary>
    /// <param name="request">检查请求。</param>
    /// <returns>令牌检查结果。</returns>
    [HttpPost("token/inspect")]
    public IActionResult InspectToken([FromBody] InspectLicenseTokenRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.LicenseToken))
        {
            return this.BadRequestApiResponse("许可证令牌不能为空。", "LICENSE_TOKEN_REQUIRED");
        }

        if (_certificateVerifier == null)
        {
            return this.BadRequestApiResponse("授权证书验签服务不可用。", "LICENSE_CERTIFICATE_VERIFIER_UNAVAILABLE");
        }

        if (!LicenseTokenCodec.TryDecode(request.LicenseToken, ResolveTokenDecryptionPrivateKeyPem(), _tokenProtectionOptions.AllowLegacyPlainTextToken, out SignedLicenseEnvelope? envelope) || envelope == null)
        {
            return this.BadRequestApiResponse("许可证令牌格式无效或无法解密。", "LICENSE_TOKEN_INVALID");
        }

        LicenseCertificateValidationResult validationResult = _certificateVerifier.Verify(envelope.CertificatePayload, envelope.CertificateSignature);
        if (!validationResult.IsValid || validationResult.Claims == null)
        {
            return this.BadRequestApiResponse(
                validationResult.ErrorMessage ?? "许可证令牌中的证书验签失败。",
                validationResult.ErrorCode ?? "LICENSE_CERTIFICATE_INVALID");
        }

        LicenseCertificateClaims claims = validationResult.Claims;
        LicenseTokenInspectionResult result = new()
        {
            Format = IsEncryptedToken(request.LicenseToken) ? "EncryptedLicenseTokenV2" : "LegacyPlaintextToken",
            LicenseKey = claims.LicenseKey,
            ExpiresAtUtc = claims.ExpiresAtUtc,
            Modules = claims.Modules,
            Features = claims.Features,
            MaxNodes = claims.MaxNodes,
            MaxDailyRequests = claims.MaxDailyRequests,
            MaxConcurrentSessions = claims.MaxConcurrentSessions
        };
        return this.OkApiResponse(result);
    }

    /// <summary>
    /// 调用开发商签发服务在线签发许可证，并可选自动激活。
    /// </summary>
    /// <param name="request">在线签发请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>签发与激活结果。</returns>
    [HttpPost("issue-online")]
    public async Task<IActionResult> IssueOnlineAsync([FromBody] IssueOnlineLicenseRequest request, CancellationToken cancellationToken)
    {
        if (_licenseIssuerClient == null)
        {
            return this.BadRequestApiResponse("开发商许可证签发服务客户端不可用。", "LICENSE_ISSUER_CLIENT_UNAVAILABLE");
        }

        if (string.IsNullOrWhiteSpace(request.LicenseKey))
        {
            return this.BadRequestApiResponse("许可证编号不能为空。", "LICENSE_KEY_REQUIRED");
        }

        if (request.ExpiresAtUtc == default)
        {
            return this.BadRequestApiResponse("许可证到期时间不能为空。", "LICENSE_EXPIRATION_REQUIRED");
        }

        string? preferredHardwareFingerprint = request.PreferredHardwareFingerprint?.Trim();
        if (request.BindCurrentHardwareFingerprint)
        {
            if (_hardwareDetector == null)
            {
                return this.BadRequestApiResponse("服务器硬件检测器不可用，无法自动绑定当前硬件。", "SERVER_HARDWARE_DETECTOR_UNAVAILABLE");
            }

            ServerHardwareSnapshot snapshot = await _hardwareDetector.CaptureHardwareStateAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(snapshot.Fingerprint))
            {
                return this.BadRequestApiResponse("当前服务器硬件指纹不可用。", "SERVER_HARDWARE_FINGERPRINT_REQUIRED");
            }

            preferredHardwareFingerprint = snapshot.Fingerprint.Trim();
        }

        LicenseIssuerIssueResult issueResult = await _licenseIssuerClient.IssueAsync(new LicenseIssuerIssueRequest
        {
            LicenseKey = request.LicenseKey,
            ExpiresAtUtc = request.ExpiresAtUtc,
            Modules = request.Modules,
            Features = request.Features,
            MaxNodes = request.MaxNodes,
            MaxDailyRequests = request.MaxDailyRequests,
            MaxConcurrentSessions = request.MaxConcurrentSessions,
            PreferredHardwareFingerprint = preferredHardwareFingerprint
        }, cancellationToken);

        if (!issueResult.Success || issueResult.Response == null)
        {
            return this.BadRequestApiResponse(
                issueResult.ErrorMessage ?? "开发商许可证签发失败。",
                issueResult.ErrorCode ?? "LICENSE_ISSUER_REQUEST_FAILED");
        }

        bool activationSuccess = false;
        string? activationErrorCode = null;
        string? activationErrorMessage = null;
        LicenseActivationResult? activationResult = null;
        if (request.AutoActivate)
        {
            object activation = await _commandBus.SendAsync<ActivateLicenseCommand, LicenseActivationResult>(new ActivateLicenseCommand
            {
                LicenseKey = issueResult.Response.LicenseKey,
                LicenseToken = issueResult.Response.LicenseToken,
                IdempotencyKey = string.IsNullOrWhiteSpace(request.ActivationIdempotencyKey)
                    ? Guid.NewGuid().ToString("N")
                    : request.ActivationIdempotencyKey.Trim()
            }, cancellationToken);

            if (activation is Insight.Shared.Results.Interfaces.IResult<LicenseActivationResult> typedActivation)
            {
                activationSuccess = typedActivation.IsSuccess;
                activationResult = typedActivation.Value;
                activationErrorCode = typedActivation.ErrorCode;
                activationErrorMessage = typedActivation.ErrorMessage;
            }
        }

        return this.OkApiResponse(new
        {
            issued = issueResult.Response,
            preferredHardwareFingerprint,
            activation = new
            {
                success = request.AutoActivate ? activationSuccess : false,
                skipped = !request.AutoActivate,
                errorCode = activationErrorCode,
                errorMessage = activationErrorMessage,
                data = activationResult
            }
        });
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

    private string? ResolveTokenDecryptionPrivateKeyPem()
    {
        if (!string.IsNullOrWhiteSpace(_tokenProtectionOptions.PrivateKeyPemFilePath))
        {
            if (!System.IO.File.Exists(_tokenProtectionOptions.PrivateKeyPemFilePath))
            {
                return null;
            }

            return System.IO.File.ReadAllText(_tokenProtectionOptions.PrivateKeyPemFilePath, Encoding.UTF8);
        }

        return string.IsNullOrWhiteSpace(_tokenProtectionOptions.PrivateKeyPem)
            ? null
            : _tokenProtectionOptions.PrivateKeyPem;
    }

    private static bool IsEncryptedToken(string licenseToken)
    {
        try
        {
            string normalized = licenseToken.Trim().Replace('-', '+').Replace('_', '/');
            int padding = normalized.Length % 4;
            if (padding > 0)
            {
                normalized = normalized.PadRight(normalized.Length + (4 - padding), '=');
            }

            string json = Encoding.UTF8.GetString(Convert.FromBase64String(normalized));
            return json.Contains("\"version\":\"v2\"", StringComparison.OrdinalIgnoreCase)
                || json.Contains("\"algorithm\":\"RSA-OAEP-256+A256GCM\"", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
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
