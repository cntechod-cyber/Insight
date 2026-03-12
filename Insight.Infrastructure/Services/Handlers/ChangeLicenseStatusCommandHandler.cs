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
/// 改变许可证状态命令处理器。
/// </summary>
public class ChangeLicenseStatusCommandHandler : ICommandHandler<ChangeLicenseStatusCommand, ChangeLicenseStatusResult>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 许可证仓储。
    /// </summary>
    private readonly IRepository<License, int> _licenseRepository;

    /// <summary>
    /// 许可证查询缓存服务。
    /// </summary>
    private readonly ILicenseQueryCache? _licenseQueryCache;

    /// <summary>
    /// 时间提供者。
    /// </summary>
    private readonly ITimeProvider _timeProvider;
    private readonly IServerHardwareDetector? _hardwareDetector;

    /// <summary>
    /// 初始化改变许可证状态命令处理器。
    /// </summary>
    /// <param name="dbContext">数据库上下文</param>
    /// <param name="unitOfWork">工作单元</param>
    /// <param name="licenseQueryCache">查询缓存服务（可选）</param>
    /// <param name="timeProvider">时间提供者（可选）</param>
    public ChangeLicenseStatusCommandHandler(
        AppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ILicenseQueryCache? licenseQueryCache = null,
        IServerHardwareDetector? hardwareDetector = null,
        ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _licenseRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork)))
            .GetRepository<License, int>();
        _licenseQueryCache = licenseQueryCache;
        _hardwareDetector = hardwareDetector;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 异步处理改变许可证状态命令。
    /// </summary>
    /// <param name="command">改变状态命令</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>操作结果</returns>
    public async Task<IResult<ChangeLicenseStatusResult>> HandleAsync(
        ChangeLicenseStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        // 验证输入
        if (string.IsNullOrWhiteSpace(command.LicenseKey))
        {
            return Result<ChangeLicenseStatusResult>.Fail("许可证密钥不能为空。", "LICENSE_KEY_REQUIRED");
        }

        var normalizedKey = command.LicenseKey.Trim();
        var utcNow = _timeProvider.UtcNow;

        // 查找许可证
        var license = await _dbContext.Licenses.FirstOrDefaultAsync(
            x => x.LicenseKey == normalizedKey,
            cancellationToken);

        if (license == null)
        {
            return Result<ChangeLicenseStatusResult>.Fail("许可证不存在。", "LICENSE_NOT_FOUND");
        }

        if (command.RequireHardwareValidation)
        {
            if (_hardwareDetector == null)
            {
                return Result<ChangeLicenseStatusResult>.Fail("服务器硬件检测器不可用。", "SERVER_HARDWARE_DETECTOR_UNAVAILABLE");
            }

            ServerHardwareSnapshot hardwareSnapshot = await _hardwareDetector.CaptureHardwareStateAsync(cancellationToken);
            string? serverFingerprint = hardwareSnapshot.Fingerprint;
            if (string.IsNullOrWhiteSpace(serverFingerprint))
            {
                return Result<ChangeLicenseStatusResult>.Fail("服务器硬件指纹不能为空。", "SERVER_HARDWARE_FINGERPRINT_REQUIRED");
            }

            serverFingerprint = serverFingerprint.Trim();
            if (!InputFormatValidator.IsValidHardwareFingerprint(serverFingerprint))
            {
                return Result<ChangeLicenseStatusResult>.Fail("服务器硬件指纹格式无效。", "SERVER_HARDWARE_FINGERPRINT_INVALID");
            }

            if (!string.IsNullOrWhiteSpace(license.ServerHardwareFingerprint) &&
                !string.Equals(license.ServerHardwareFingerprint, serverFingerprint, StringComparison.Ordinal))
            {
                return Result<ChangeLicenseStatusResult>.Fail(
                    "当前服务器硬件与许可证绑定的硬件不一致。",
                    "SERVER_HARDWARE_MISMATCH");
            }
        }

        // 验证操作的有效性并执行相应的状态转换
        var currentStatus = license.Status;
        var newStatus = currentStatus;

        try
        {
            newStatus = command.Operation switch
            {
                LicenseStatusChangeOperation.Downgrade => PerformDowngrade(license, utcNow),
                LicenseStatusChangeOperation.Lock => PerformLock(license, utcNow),
                LicenseStatusChangeOperation.Restore => PerformRestore(license, utcNow),
                LicenseStatusChangeOperation.Renew => PerformRenew(license, command.RenewDays ?? 30, utcNow),
                LicenseStatusChangeOperation.Suspend => PerformSuspend(license, utcNow),
                _ => throw new InvalidOperationException($"未知的操作：{command.Operation}")
            };
        }
        catch (InvalidOperationException ex)
        {
            return Result<ChangeLicenseStatusResult>.Fail(ex.Message, "INVALID_STATE_TRANSITION");
        }

        // 更新许可证
        license.Status = newStatus;
        license.UpdatedAt = utcNow;
        license.UpdatedBy = command.ChangedBy ?? "system";

        await _licenseRepository.UpdateAsync(license, cancellationToken);

        // 清除缓存
        if (_licenseQueryCache != null)
        {
            await _licenseQueryCache.InvalidateAsync(normalizedKey, cancellationToken);
        }

        var result = new ChangeLicenseStatusResult
        {
            Success = true,
            NewStatus = newStatus,
            Message = $"许可证状态已从 {currentStatus} 改为 {newStatus}。原因：{command.Reason ?? "管理操作"}",
            ChangedAt = utcNow
        };

        return Result<ChangeLicenseStatusResult>.Success(result);
    }

    /// <summary>
    /// 执行降级操作（Active → Expired）。
    /// </summary>
    private static LicenseStatus PerformDowngrade(License license, DateTime utcNow)
    {
        if (license.Status != LicenseStatus.Active)
        {
            throw new InvalidOperationException($"只能对 Active 状态的许可证进行降级操作，当前状态：{license.Status}");
        }

        license.ExpiresAt = utcNow.AddSeconds(-1); // 设置为已过期
        return LicenseStatus.Expired;
    }

    /// <summary>
    /// 执行锁定操作（任何状态 → Revoked）。
    /// </summary>
    private static LicenseStatus PerformLock(License license, DateTime utcNow)
    {
        if (license.Status == LicenseStatus.Revoked)
        {
            throw new InvalidOperationException("许可证已锁定，无需重复锁定。");
        }

        return LicenseStatus.Revoked;
    }

    /// <summary>
    /// 执行恢复操作（Revoked → Active）。
    /// </summary>
    private static LicenseStatus PerformRestore(License license, DateTime utcNow)
    {
        if (license.Status != LicenseStatus.Revoked)
        {
            throw new InvalidOperationException($"只能恢复 Revoked 状态的许可证，当前状态：{license.Status}");
        }

        // 恢复时将过期时间延长 30 天
        license.ExpiresAt = utcNow.AddDays(30);
        return LicenseStatus.Active;
    }

    /// <summary>
    /// 执行续期操作（延长过期时间）。
    /// </summary>
    private static LicenseStatus PerformRenew(License license, int renewDays, DateTime utcNow)
    {
        if (license.Status == LicenseStatus.Revoked)
        {
            throw new InvalidOperationException("已吊销的许可证无法续期，请先恢复。");
        }

        // 如果许可证已过期，从当前时间开始计算；否则从过期时间之后开始计算
        if (license.ExpiresAt < utcNow)
        {
            license.ExpiresAt = utcNow.AddDays(renewDays);
        }
        else
        {
            license.ExpiresAt = license.ExpiresAt.AddDays(renewDays);
        }

        // 恢复到 Active 状态（如果之前是 Expired 或 Suspended）
        return license.Status == LicenseStatus.Suspended || license.Status == LicenseStatus.Expired
            ? LicenseStatus.Active
            : license.Status;
    }

    /// <summary>
    /// 执行暂停操作（Active → Suspended）。
    /// </summary>
    private static LicenseStatus PerformSuspend(License license, DateTime utcNow)
    {
        if (license.Status != LicenseStatus.Active)
        {
            throw new InvalidOperationException($"只能暂停 Active 状态的许可证，当前状态：{license.Status}");
        }

        return LicenseStatus.Suspended;
    }
}
