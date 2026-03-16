using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Validation;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Interfaces;
using Insight.Infrastructure.Options;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Insight.Application.Services;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 授权激活命令处理器。
/// </summary>
public class ActivateLicenseCommandHandler : ICommandHandler<ActivateLicenseCommand, LicenseActivationResult>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 授权仓储。
    /// </summary>
    private readonly IRepository<License, int> _licenseRepository;

    /// <summary>
    /// 授权查询缓存服务。
    /// </summary>
    private readonly ILicenseQueryCache? _licenseQueryCache;

    /// <summary>
    /// 时间提供者。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 服务器硬件检测器。
    /// </summary>
    private readonly IServerHardwareDetector? _hardwareDetector;

    /// <summary>
    /// 许可证证书验签服务。
    /// </summary>
    private readonly ILicenseCertificateVerifier? _licenseCertificateVerifier;

    /// <summary>
    /// 许可证证书配置项。
    /// </summary>
    private readonly LicenseCertificateOptions _certificateOptions;

    /// <summary>
    /// 许可证令牌保护配置项。
    /// </summary>
    private readonly LicenseTokenProtectionOptions _tokenProtectionOptions;

    /// <summary>
    /// 初始化授权激活命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="licenseQueryCache">授权查询缓存服务。</param>
    /// <param name="hardwareDetector">服务器硬件检测器。</param>
    /// <param name="licenseCertificateVerifier">许可证证书验签服务。</param>
    /// <param name="certificateOptions">许可证证书配置项。</param>
    /// <param name="timeProvider">时间提供者。</param>
    public ActivateLicenseCommandHandler(
        AppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ILicenseQueryCache? licenseQueryCache = null,
        IServerHardwareDetector? hardwareDetector = null,
        ILicenseCertificateVerifier? licenseCertificateVerifier = null,
        IOptions<LicenseCertificateOptions>? certificateOptions = null,
        IOptions<LicenseTokenProtectionOptions>? tokenProtectionOptions = null,
        ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _licenseRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<License, int>();
        _licenseQueryCache = licenseQueryCache;
        _hardwareDetector = hardwareDetector;
        _licenseCertificateVerifier = licenseCertificateVerifier;
        _certificateOptions = certificateOptions?.Value ?? new LicenseCertificateOptions();
        _tokenProtectionOptions = tokenProtectionOptions?.Value ?? new LicenseTokenProtectionOptions();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理授权激活命令并返回激活结果。
    /// </summary>
    /// <param name="command">授权激活命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>授权激活处理结果。</returns>
    public async Task<IResult<LicenseActivationResult>> HandleAsync(ActivateLicenseCommand command, CancellationToken cancellationToken = default)
    {
        if (_hardwareDetector == null)
        {
            return Result<LicenseActivationResult>.Fail("服务器硬件检测器不可用。", "SERVER_HARDWARE_DETECTOR_UNAVAILABLE");
        }

        string? resolvedCertificatePayload = command.CertificatePayload;
        string? resolvedCertificateSignature = command.CertificateSignature;
        if (!string.IsNullOrWhiteSpace(command.LicenseToken))
        {
            if (!LicenseTokenCodec.TryDecode(command.LicenseToken, ResolveTokenDecryptionPrivateKeyPem(), _tokenProtectionOptions.AllowLegacyPlainTextToken, out SignedLicenseEnvelope? envelope) || envelope == null)
            {
                return Result<LicenseActivationResult>.Fail("许可证令牌格式无效。", "LICENSE_TOKEN_INVALID");
            }

            resolvedCertificatePayload = envelope.CertificatePayload;
            resolvedCertificateSignature = envelope.CertificateSignature;
        }

        ServerHardwareSnapshot hardwareSnapshot = await _hardwareDetector.CaptureHardwareStateAsync(cancellationToken);
        string? serverFingerprint = hardwareSnapshot.Fingerprint;
        if (string.IsNullOrWhiteSpace(serverFingerprint))
        {
            return Result<LicenseActivationResult>.Fail("服务器硬件指纹不能为空。", "SERVER_HARDWARE_FINGERPRINT_REQUIRED");
        }

        string normalizedLicenseKey = command.LicenseKey.Trim();
        serverFingerprint = serverFingerprint.Trim();
        if (!InputFormatValidator.IsValidHardwareFingerprint(serverFingerprint))
        {
            return Result<LicenseActivationResult>.Fail("服务器硬件指纹格式无效。", "SERVER_HARDWARE_FINGERPRINT_INVALID");
        }

        DateTime utcNow = _timeProvider.UtcNow;
        DateTime? certificateExpiresAtUtc = null;
        LicenseCertificateClaims? certificateClaims = null;
        bool hasCertificatePayload = !string.IsNullOrWhiteSpace(resolvedCertificatePayload);
        bool hasCertificateSignature = !string.IsNullOrWhiteSpace(resolvedCertificateSignature);
        if (_certificateOptions.RequireSignedCertificate && (!hasCertificatePayload || !hasCertificateSignature))
        {
            return Result<LicenseActivationResult>.Fail("激活需要提供授权证书与签名。", "LICENSE_CERTIFICATE_REQUIRED");
        }

        if (hasCertificatePayload || hasCertificateSignature)
        {
            if (_licenseCertificateVerifier == null)
            {
                return Result<LicenseActivationResult>.Fail("授权证书验签服务不可用。", "LICENSE_CERTIFICATE_VERIFIER_UNAVAILABLE");
            }

            LicenseCertificateValidationResult certificateValidationResult = _licenseCertificateVerifier.Verify(
                resolvedCertificatePayload ?? string.Empty,
                resolvedCertificateSignature ?? string.Empty);
            if (!certificateValidationResult.IsValid)
            {
                return Result<LicenseActivationResult>.Fail(
                    certificateValidationResult.ErrorMessage ?? "授权证书验签失败。",
                    certificateValidationResult.ErrorCode ?? "LICENSE_CERTIFICATE_INVALID");
            }

            LicenseCertificateClaims claims = certificateValidationResult.Claims!;
            if (string.IsNullOrWhiteSpace(normalizedLicenseKey))
            {
                normalizedLicenseKey = claims.LicenseKey.Trim();
            }
            else if (!string.Equals(claims.LicenseKey, normalizedLicenseKey, StringComparison.Ordinal))
            {
                return Result<LicenseActivationResult>.Fail("授权证书与激活的 LicenseKey 不一致。", "LICENSE_CERTIFICATE_KEY_MISMATCH");
            }

            if (claims.ExpiresAtUtc <= utcNow)
            {
                return Result<LicenseActivationResult>.Fail("授权证书已过期。", "LICENSE_CERTIFICATE_EXPIRED");
            }

            certificateExpiresAtUtc = claims.ExpiresAtUtc;
            certificateClaims = claims;
        }

        if (string.IsNullOrWhiteSpace(normalizedLicenseKey))
        {
            return Result<LicenseActivationResult>.Fail("授权码不能为空。", "LICENSE_KEY_REQUIRED");
        }

        if (certificateClaims?.MaxNodes is int maxNodes)
        {
            if (maxNodes <= 0)
            {
                return Result<LicenseActivationResult>.Fail("授权证书中的最大节点数无效。", "LICENSE_MAX_NODES_INVALID");
            }

            string[] activeFingerprints = await _dbContext.Licenses
                .AsNoTracking()
                .Where(x => x.Status == LicenseStatus.Active &&
                            x.ExpiresAt > utcNow &&
                            !string.IsNullOrWhiteSpace(x.ServerHardwareFingerprint))
                .Select(x => x.ServerHardwareFingerprint!)
                .Distinct()
                .ToArrayAsync(cancellationToken);
            bool serverAlreadyActivated = activeFingerprints.Any(x => string.Equals(x, serverFingerprint, StringComparison.Ordinal));
            if (!serverAlreadyActivated && activeFingerprints.Length >= maxNodes)
            {
                return Result<LicenseActivationResult>.Fail("已超过许可证允许的最大节点数。", "LICENSE_MAX_NODES_EXCEEDED");
            }
        }

        if (certificateClaims?.MaxDailyRequests is int maxDailyRequests && maxDailyRequests <= 0)
        {
            return Result<LicenseActivationResult>.Fail("授权证书中的每日请求配额无效。", "LICENSE_MAX_DAILY_REQUESTS_INVALID");
        }

        if (certificateClaims?.MaxConcurrentSessions is int maxConcurrentSessions && maxConcurrentSessions <= 0)
        {
            return Result<LicenseActivationResult>.Fail("授权证书中的并发会话配额无效。", "LICENSE_MAX_CONCURRENT_SESSIONS_INVALID");
        }

        License? license = await _dbContext.Licenses.FirstOrDefaultAsync(
            x => x.LicenseKey == normalizedLicenseKey,
            cancellationToken);

        if (license == null)
        {
            license = new License
            {
                LicenseKey = normalizedLicenseKey,
                ServerHardwareFingerprint = serverFingerprint,
                ActivatedAt = utcNow,
                ServerHardwareVerifiedAt = utcNow,
                ExpiresAt = certificateExpiresAtUtc ?? utcNow.AddDays(30),
                Status = LicenseStatus.Active,
                LicensedModules = certificateClaims?.Modules,
                LicensedFeatures = certificateClaims?.Features,
                MaxNodes = certificateClaims?.MaxNodes,
                MaxDailyRequests = certificateClaims?.MaxDailyRequests,
                MaxConcurrentSessions = certificateClaims?.MaxConcurrentSessions,
                CreatedAt = utcNow,
                CreatedBy = "system"
            };
            await _licenseRepository.AddAsync(license, cancellationToken);
        }
        else
        {
            if (license.Status == LicenseStatus.Revoked)
            {
                return Result<LicenseActivationResult>.Fail("授权已吊销，无法激活。", "LICENSE_REVOKED");
            }

            // 检查服务器硬件指纹是否与许可证已绑定的指纹一致
            if (!string.IsNullOrWhiteSpace(license.ServerHardwareFingerprint) &&
                !string.Equals(license.ServerHardwareFingerprint, serverFingerprint, StringComparison.Ordinal))
            {
                return Result<LicenseActivationResult>.Fail(
                    "许可证已绑定到不同的服务器硬件。无法在当前服务器激活。", 
                    "LICENSE_SERVER_MISMATCH");
            }

            license.ServerHardwareFingerprint = serverFingerprint;
            license.ActivatedAt = utcNow;
            license.ServerHardwareVerifiedAt = utcNow;
            license.ExpiresAt = certificateExpiresAtUtc ?? utcNow.AddDays(30);
            license.Status = LicenseStatus.Active;
            if (certificateClaims != null)
            {
                license.LicensedModules = certificateClaims.Modules;
                license.LicensedFeatures = certificateClaims.Features;
                license.MaxNodes = certificateClaims.MaxNodes;
                license.MaxDailyRequests = certificateClaims.MaxDailyRequests;
                license.MaxConcurrentSessions = certificateClaims.MaxConcurrentSessions;
            }
            license.UpdatedAt = utcNow;
            license.UpdatedBy = "system";
            await _licenseRepository.UpdateAsync(license, cancellationToken);
        }

        LicenseActivationResult result = new(
            license.Id,
            license.LicenseKey,
            license.Status.ToString(),
            license.ActivatedAt ?? utcNow);
        if (_licenseQueryCache != null)
        {
            LicenseSummary summary = new(
                license.Id,
                license.LicenseKey,
                license.Status.ToString(),
                license.ActivatedAt,
                license.ExpiresAt,
                license.ServerHardwareFingerprint);
            await _licenseQueryCache.MarkExistingAsync(summary, cancellationToken);
        }

        return Result<LicenseActivationResult>.Success(result);
    }

    private string? ResolveTokenDecryptionPrivateKeyPem()
    {
        if (!string.IsNullOrWhiteSpace(_tokenProtectionOptions.PrivateKeyPemFilePath))
        {
            if (!File.Exists(_tokenProtectionOptions.PrivateKeyPemFilePath))
            {
                return null;
            }

            return File.ReadAllText(_tokenProtectionOptions.PrivateKeyPemFilePath, Encoding.UTF8);
        }

        return string.IsNullOrWhiteSpace(_tokenProtectionOptions.PrivateKeyPem)
            ? null
            : _tokenProtectionOptions.PrivateKeyPem;
    }
}
