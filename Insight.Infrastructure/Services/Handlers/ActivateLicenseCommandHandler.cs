using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Validation;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Interfaces;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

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
    private readonly ITimeProvider _timeProvider;
    private readonly IServerHardwareDetector? _hardwareDetector;

    /// <summary>
    /// 初始化授权激活命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="licenseQueryCache">授权查询缓存服务。</param>
    public ActivateLicenseCommandHandler(
        AppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ILicenseQueryCache? licenseQueryCache = null,
        IServerHardwareDetector? hardwareDetector = null,
        ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _licenseRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<License, int>();
        _licenseQueryCache = licenseQueryCache;
        _hardwareDetector = hardwareDetector;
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
        if (string.IsNullOrWhiteSpace(command.LicenseKey))
        {
            return Result<LicenseActivationResult>.Fail("授权码不能为空。", "LICENSE_KEY_REQUIRED");
        }

        if (_hardwareDetector == null)
        {
            return Result<LicenseActivationResult>.Fail("服务器硬件检测器不可用。", "SERVER_HARDWARE_DETECTOR_UNAVAILABLE");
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
                ExpiresAt = utcNow.AddDays(30),
                Status = LicenseStatus.Active,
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
            license.ExpiresAt = utcNow.AddDays(30);
            license.Status = LicenseStatus.Active;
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
}
