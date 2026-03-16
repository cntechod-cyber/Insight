using Insight.LicenseIssuer.Models;
using Insight.LicenseIssuer.Options;
using Insight.LicenseIssuer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Insight.LicenseIssuer.Controllers.Api;

/// <summary>
/// 开发商许可证签发控制器。
/// </summary>
[ApiController]
[Route("api/v1/issuer/licenses")]
public sealed class LicenseIssuerController : ControllerBase
{
    private readonly LicenseIssuanceService _licenseIssuanceService;
    private readonly IssuerSecurityOptions _securityOptions;

    /// <summary>
    /// 初始化许可证签发控制器。
    /// </summary>
    /// <param name="licenseIssuanceService">签发服务。</param>
    /// <param name="securityOptions">安全配置。</param>
    public LicenseIssuerController(LicenseIssuanceService licenseIssuanceService, IOptions<IssuerSecurityOptions> securityOptions)
    {
        _licenseIssuanceService = licenseIssuanceService ?? throw new ArgumentNullException(nameof(licenseIssuanceService));
        _securityOptions = securityOptions?.Value ?? throw new ArgumentNullException(nameof(securityOptions));
    }

    /// <summary>
    /// 在线签发许可证。
    /// </summary>
    /// <param name="request">签发请求。</param>
    /// <returns>签发结果。</returns>
    [HttpPost("issue")]
    public IActionResult Issue([FromBody] IssueLicenseRequest request)
    {
        if (!Request.Headers.TryGetValue("X-Issuer-Key", out var apiKey) || !string.Equals(apiKey.ToString(), _securityOptions.IssueApiKey, StringComparison.Ordinal))
        {
            return Unauthorized("invalid issuer api key");
        }

        if (string.IsNullOrWhiteSpace(request.LicenseKey))
        {
            return BadRequest("licenseKey is required");
        }

        if (request.ExpiresAtUtc == default)
        {
            return BadRequest("expiresAtUtc is required");
        }

        IssueLicenseResponse response = _licenseIssuanceService.Issue(request);
        return Ok(response);
    }
}