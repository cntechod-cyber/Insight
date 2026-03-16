using Insight.Application.Models;
using Insight.LicenseIssuer.Models;
using Insight.LicenseIssuer.Options;
using Insight.LicenseIssuer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Insight.LicenseIssuer.Controllers.Api;

/// <summary>
/// 外部授权心跳验证控制器。
/// </summary>
[ApiController]
[Route("api/v1/issuer/heartbeats")]
public sealed class LicenseHeartbeatController : ControllerBase
{
    private readonly IssuedLicenseRegistry _registry;
    private readonly IssuerSecurityOptions _securityOptions;

    /// <summary>
    /// 初始化外部授权心跳验证控制器。
    /// </summary>
    /// <param name="registry">许可证注册表。</param>
    /// <param name="securityOptions">安全配置。</param>
    public LicenseHeartbeatController(IssuedLicenseRegistry registry, IOptions<IssuerSecurityOptions> securityOptions)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _securityOptions = securityOptions?.Value ?? throw new ArgumentNullException(nameof(securityOptions));
    }

    /// <summary>
    /// 校验外部授权心跳。
    /// </summary>
    /// <param name="request">心跳请求。</param>
    /// <returns>心跳验证结果。</returns>
    [HttpPost("validate")]
    public IActionResult Validate([FromBody] ExternalLicenseHeartbeatRequest request)
    {
        if (!Request.Headers.TryGetValue("X-Heartbeat-Key", out var apiKey) || !string.Equals(apiKey.ToString(), _securityOptions.HeartbeatApiKey, StringComparison.Ordinal))
        {
            return Unauthorized("invalid heartbeat api key");
        }

        if (string.IsNullOrWhiteSpace(request.LicenseKey) || string.IsNullOrWhiteSpace(request.HardwareFingerprint))
        {
            return BadRequest(new ExternalLicenseHeartbeatResponse
            {
                Authorized = false,
                Status = "InvalidRequest",
                Message = "licenseKey and hardwareFingerprint are required",
                CheckedAtUtc = DateTime.UtcNow
            });
        }

        IssuedLicenseRecord? record = _registry.Find(request.LicenseKey.Trim());
        if (record == null)
        {
            return Ok(new ExternalLicenseHeartbeatResponse
            {
                Authorized = false,
                Status = "LicenseNotFound",
                Message = "外部授权中心不存在该许可证。",
                CheckedAtUtc = DateTime.UtcNow
            });
        }

        if (!string.Equals(record.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return Ok(new ExternalLicenseHeartbeatResponse
            {
                Authorized = false,
                Status = "LicenseInactive",
                Message = "许可证当前不是有效状态。",
                BoundHardwareFingerprint = record.BoundHardwareFingerprint,
                CheckedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = record.ExpiresAtUtc
            });
        }

        if (record.ExpiresAtUtc <= DateTime.UtcNow)
        {
            return Ok(new ExternalLicenseHeartbeatResponse
            {
                Authorized = false,
                Status = "Expired",
                Message = "许可证已过期。",
                BoundHardwareFingerprint = record.BoundHardwareFingerprint,
                CheckedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = record.ExpiresAtUtc
            });
        }

        string hardwareFingerprint = request.HardwareFingerprint.Trim();
        if (string.IsNullOrWhiteSpace(record.BoundHardwareFingerprint))
        {
            record = _registry.BindHardwareFingerprint(record.LicenseKey, hardwareFingerprint) ?? record;
        }
        else if (!string.Equals(record.BoundHardwareFingerprint, hardwareFingerprint, StringComparison.Ordinal))
        {
            return Ok(new ExternalLicenseHeartbeatResponse
            {
                Authorized = false,
                Status = "FingerprintMismatch",
                Message = "外部授权中心检测到硬件指纹不匹配。",
                BoundHardwareFingerprint = record.BoundHardwareFingerprint,
                CheckedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = record.ExpiresAtUtc
            });
        }

        return Ok(new ExternalLicenseHeartbeatResponse
        {
            Authorized = true,
            Status = "Authorized",
            Message = "外部授权心跳验证通过。",
            BoundHardwareFingerprint = record.BoundHardwareFingerprint,
            CheckedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = record.ExpiresAtUtc
        });
    }
}