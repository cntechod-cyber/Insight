using Microsoft.EntityFrameworkCore;
using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Web.Services;

/// <summary>
/// 系统恢复命令处理器。
/// </summary>
public class RecoverSystemCommandHandler : ICommandHandler<RecoverSystemCommand, SystemRecoverResult>
{
    private const int MaxAdminKeyFailures = 5;

    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;
    private readonly IAdminKeyService _adminKeyService;
    private readonly IFailureCounter _failureCounter;

    /// <summary>
    /// 初始化系统恢复命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="adminKeyService">管理员密钥校验服务。</param>
    /// <param name="failureCounter">失败计数器。</param>
    public RecoverSystemCommandHandler(AppDbContext dbContext, IAdminKeyService adminKeyService, IFailureCounter failureCounter)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _adminKeyService = adminKeyService ?? throw new ArgumentNullException(nameof(adminKeyService));
        _failureCounter = failureCounter ?? throw new ArgumentNullException(nameof(failureCounter));
    }

    /// <summary>
    /// 执行系统恢复命令。
    /// </summary>
    /// <param name="command">恢复命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>恢复处理结果。</returns>
    public async Task<IResult<SystemRecoverResult>> HandleAsync(RecoverSystemCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.AdminKey))
        {
            return Result<SystemRecoverResult>.Fail("管理员密钥不能为空。", "ADMIN_KEY_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.RecoveryToken))
        {
            return Result<SystemRecoverResult>.Fail("恢复令牌不能为空。", "RECOVERY_TOKEN_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.HardwareFingerprint))
        {
            return Result<SystemRecoverResult>.Fail("硬件指纹不能为空。", "HARDWARE_FINGERPRINT_REQUIRED");
        }

        DateTime utcNow = DateTime.UtcNow;
        string normalizedToken = command.RecoveryToken.Trim();
        string fingerprint = command.HardwareFingerprint.Trim();
        string failureKey = $"recover-admin:{fingerprint}";

        long currentFailures = await _failureCounter.GetAsync(failureKey, cancellationToken);
        if (currentFailures >= MaxAdminKeyFailures)
        {
            return Result<SystemRecoverResult>.Fail("管理员密钥尝试次数过多，请稍后再试。", "ADMIN_KEY_LOCKED");
        }

        RecoveryToken? token = await _dbContext.RecoveryTokens.FirstOrDefaultAsync(
            x => x.Token == normalizedToken && x.ConsumedAt == null && x.ExpiresAt > utcNow,
            cancellationToken);

        if (token == null)
        {
            return Result<SystemRecoverResult>.Fail("恢复令牌无效或已过期。", "RECOVERY_TOKEN_INVALID");
        }

        bool adminKeyValid = await _adminKeyService.ValidateAsync(command.AdminKey, cancellationToken);
        if (!adminKeyValid)
        {
            long failures = await _failureCounter.IncrementAsync(failureKey, cancellationToken);
            if (failures >= MaxAdminKeyFailures)
            {
                return Result<SystemRecoverResult>.Fail("管理员密钥尝试次数过多，请稍后再试。", "ADMIN_KEY_LOCKED");
            }

            return Result<SystemRecoverResult>.Fail("管理员密钥无效。", "ADMIN_KEY_INVALID");
        }

        await _failureCounter.ResetAsync(failureKey, cancellationToken);

        token.ConsumedAt = utcNow;
        token.ConsumedBy = "system";

        HardwareProfile? profile = await _dbContext.HardwareProfiles.FirstOrDefaultAsync(
            x => x.Fingerprint == fingerprint,
            cancellationToken);

        if (profile == null)
        {
            profile = new HardwareProfile
            {
                Fingerprint = fingerprint,
                MachineName = $"machine-{fingerprint[..Math.Min(12, fingerprint.Length)]}",
                LastSeenAtUtc = utcNow,
                CreatedAt = utcNow,
                CreatedBy = "system"
            };
            await _dbContext.HardwareProfiles.AddAsync(profile, cancellationToken);
        }
        else
        {
            profile.LastSeenAtUtc = utcNow;
            profile.UpdatedAt = utcNow;
            profile.UpdatedBy = "system";
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        SystemRecoverResult result = new(Guid.NewGuid().ToString("N"), "系统恢复检查已完成。", utcNow);
        return Result<SystemRecoverResult>.Success(result);
    }
}
