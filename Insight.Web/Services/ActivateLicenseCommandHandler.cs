using Microsoft.EntityFrameworkCore;
using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Web.Services;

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
    /// 初始化授权激活命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public ActivateLicenseCommandHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 执行授权激活命令。
    /// </summary>
    /// <param name="command">激活命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>激活处理结果。</returns>
    public async Task<IResult<LicenseActivationResult>> HandleAsync(ActivateLicenseCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.LicenseKey))
        {
            return Result<LicenseActivationResult>.Fail("授权码不能为空。", "LICENSE_KEY_REQUIRED");
        }

        string normalizedLicenseKey = command.LicenseKey.Trim();
        string fingerprint = command.HardwareFingerprint.Trim();
        DateTime utcNow = DateTime.UtcNow;

        License? license = await _dbContext.Licenses.FirstOrDefaultAsync(
            x => x.LicenseKey == normalizedLicenseKey,
            cancellationToken);

        if (license == null)
        {
            license = new License
            {
                LicenseKey = normalizedLicenseKey,
                HardwareFingerprint = fingerprint,
                ActivatedAt = utcNow,
                ExpiresAt = utcNow.AddDays(30),
                Status = LicenseStatus.Active,
                CreatedAt = utcNow,
                CreatedBy = "system"
            };
            await _dbContext.Licenses.AddAsync(license, cancellationToken);
        }
        else
        {
            if (license.Status == LicenseStatus.Revoked)
            {
                return Result<LicenseActivationResult>.Fail("授权已吊销，无法激活。", "LICENSE_REVOKED");
            }

            if (!string.IsNullOrWhiteSpace(license.HardwareFingerprint) &&
                !string.Equals(license.HardwareFingerprint, fingerprint, StringComparison.Ordinal))
            {
                return Result<LicenseActivationResult>.Fail("硬件指纹与授权绑定不匹配。", "LICENSE_HARDWARE_MISMATCH");
            }

            license.HardwareFingerprint = fingerprint;
            license.ActivatedAt = utcNow;
            license.ExpiresAt = utcNow.AddDays(30);
            license.Status = LicenseStatus.Active;
            license.UpdatedAt = utcNow;
            license.UpdatedBy = "system";
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        LicenseActivationResult result = new(
            license.Id,
            license.LicenseKey,
            license.Status.ToString(),
            license.ActivatedAt ?? utcNow);

        return Result<LicenseActivationResult>.Success(result);
    }
}
