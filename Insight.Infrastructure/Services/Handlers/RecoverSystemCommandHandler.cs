using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 系统恢复命令处理器。
/// </summary>
public class RecoverSystemCommandHandler : ICommandHandler<RecoverSystemCommand, SystemRecoverResult>
{
    /// <summary>
    /// 管理员密钥最大失败次数。
    /// </summary>
    private const int MaxAdminKeyFailures = 5;
    private const int MinRecoveryTokenLength = 12;
    private const int MaxRecoveryTokenLength = 128;

    /// <summary>
    /// 恢复流程锁租约时长。
    /// </summary>
    private static readonly TimeSpan RecoverFlowLockExpiry = TimeSpan.FromSeconds(15);
    /// <summary>
    /// 恢复流程锁最大等待时长。
    /// </summary>
    private static readonly TimeSpan RecoverFlowLockWaitTime = TimeSpan.FromSeconds(2);
    /// <summary>
    /// 恢复流程锁重试间隔。
    /// </summary>
    private static readonly TimeSpan RecoverFlowLockRetryTime = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 管理员密钥校验服务。
    /// </summary>
    private readonly IAdminKeyService _adminKeyService;
    /// <summary>
    /// 失败计数器。
    /// </summary>
    private readonly IFailureCounter _failureCounter;
    /// <summary>
    /// 分布式锁服务。
    /// </summary>
    private readonly IDistributedLock _distributedLock;
    private readonly IRepository<HardwareProfile, int> _hardwareProfileRepository;
    private readonly IRepository<RecoveryToken, int> _recoveryTokenRepository;

    /// <summary>
    /// 初始化系统恢复命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="adminKeyService">管理员密钥校验服务。</param>
    /// <param name="failureCounter">失败计数器。</param>
    /// <param name="distributedLock">分布式锁服务。</param>
    public RecoverSystemCommandHandler(AppDbContext dbContext, IAdminKeyService adminKeyService, IFailureCounter failureCounter, IDistributedLock distributedLock, IUnitOfWork unitOfWork)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _adminKeyService = adminKeyService ?? throw new ArgumentNullException(nameof(adminKeyService));
        _failureCounter = failureCounter ?? throw new ArgumentNullException(nameof(failureCounter));
        _distributedLock = distributedLock ?? throw new ArgumentNullException(nameof(distributedLock));
        IUnitOfWork nonNullUnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _hardwareProfileRepository = nonNullUnitOfWork.GetRepository<HardwareProfile, int>();
        _recoveryTokenRepository = nonNullUnitOfWork.GetRepository<RecoveryToken, int>();
    }

    /// <summary>
    /// 处理系统恢复命令并返回恢复结果。
    /// </summary>
    /// <param name="command">系统恢复命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>系统恢复处理结果。</returns>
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

        string normalizedAdminKey = command.AdminKey.Trim();
        DateTime utcNow = DateTime.UtcNow;
        string normalizedToken = command.RecoveryToken.Trim();
        string fingerprint = command.HardwareFingerprint.Trim();
        if (!IsValidRecoveryToken(normalizedToken))
        {
            return Result<SystemRecoverResult>.Fail("恢复令牌格式无效。", "RECOVERY_TOKEN_INVALID_FORMAT");
        }

        if (!IsValidHardwareFingerprint(fingerprint))
        {
            return Result<SystemRecoverResult>.Fail("硬件指纹格式无效。", "HARDWARE_FINGERPRINT_INVALID");
        }

        string failureKey = $"recover-admin:{fingerprint}";
        string recoverFlowLockResource = $"recover-flow:{fingerprint}";

        await using IDistributedLockHandle recoverFlowHandle = await _distributedLock.AcquireAsync(
            recoverFlowLockResource,
            RecoverFlowLockExpiry,
            RecoverFlowLockWaitTime,
            RecoverFlowLockRetryTime,
            cancellationToken);
        if (!recoverFlowHandle.IsAcquired)
        {
            return Result<SystemRecoverResult>.Fail("系统恢复请求正在处理中，请稍后重试。", "RECOVERY_IN_PROGRESS");
        }

        long currentFailures = await _failureCounter.GetAsync(failureKey, cancellationToken);
        if (currentFailures >= MaxAdminKeyFailures)
        {
            return Result<SystemRecoverResult>.Fail("管理员密钥尝试次数过多，请稍后再试。", "ADMIN_KEY_LOCKED");
        }

        bool adminKeyValid = await _adminKeyService.ValidateAsync(normalizedAdminKey, cancellationToken);
        if (!adminKeyValid)
        {
            long failures = await _failureCounter.IncrementAsync(failureKey, cancellationToken);
            if (failures >= MaxAdminKeyFailures)
            {
                return Result<SystemRecoverResult>.Fail("管理员密钥尝试次数过多，请稍后再试。", "ADMIN_KEY_LOCKED");
            }

            return Result<SystemRecoverResult>.Fail("管理员密钥无效。", "ADMIN_KEY_INVALID");
        }

        bool consumed = await ConsumeRecoveryTokenAsync(normalizedToken, utcNow, cancellationToken);
        if (!consumed)
        {
            return Result<SystemRecoverResult>.Fail("恢复令牌无效或已过期。", "RECOVERY_TOKEN_INVALID");
        }

        await _failureCounter.ResetAsync(failureKey, cancellationToken);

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
            await _hardwareProfileRepository.AddAsync(profile, cancellationToken);
        }
        else
        {
            profile.LastSeenAtUtc = utcNow;
            profile.UpdatedAt = utcNow;
            profile.UpdatedBy = "system";
            await _hardwareProfileRepository.UpdateAsync(profile, cancellationToken);
        }

        SystemRecoverResult result = new(Guid.NewGuid().ToString("N"), "系统恢复检查已完成。", utcNow);
        return Result<SystemRecoverResult>.Success(result);
    }

    /// <summary>
    /// 消耗恢复令牌，确保同一令牌只能被使用一次。
    /// </summary>
    /// <param name="normalizedToken">标准化后的恢复令牌。</param>
    /// <param name="utcNow">当前 UTC 时间。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>令牌是否成功被消耗。</returns>
    private async Task<bool> ConsumeRecoveryTokenAsync(string normalizedToken, DateTime utcNow, CancellationToken cancellationToken)
    {
        if (!string.Equals(_dbContext.Database.ProviderName, "Microsoft.EntityFrameworkCore.InMemory", StringComparison.Ordinal))
        {
            int affectedRows = await _dbContext.RecoveryTokens
                .Where(x => x.Token == normalizedToken && x.ConsumedAt == null && x.ExpiresAt > utcNow)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(x => x.ConsumedAt, utcNow)
                        .SetProperty(x => x.ConsumedBy, "system")
                        .SetProperty(x => x.UpdatedAt, utcNow)
                        .SetProperty(x => x.UpdatedBy, "system"),
                    cancellationToken);
            return affectedRows > 0;
        }

        string lockResource = $"recover-token:{normalizedToken}";
        await using IDistributedLockHandle handle = await _distributedLock.AcquireAsync(
            lockResource,
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(2),
            TimeSpan.FromMilliseconds(100),
            cancellationToken);
        if (!handle.IsAcquired)
        {
            return false;
        }

        RecoveryToken? token = await _dbContext.RecoveryTokens.FirstOrDefaultAsync(
            x => x.Token == normalizedToken && x.ConsumedAt == null && x.ExpiresAt > utcNow,
            cancellationToken);
        if (token == null)
        {
            return false;
        }

        token.ConsumedAt = utcNow;
        token.ConsumedBy = "system";
        token.UpdatedAt = utcNow;
        token.UpdatedBy = "system";
        await _recoveryTokenRepository.UpdateAsync(token, cancellationToken);
        return true;
    }

    private static bool IsValidRecoveryToken(string token)
    {
        if (token.Length < MinRecoveryTokenLength || token.Length > MaxRecoveryTokenLength)
        {
            return false;
        }

        return token.All(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_');
    }

    private static bool IsValidHardwareFingerprint(string fingerprint)
    {
        if (fingerprint.Length < 8 || fingerprint.Length > 128)
        {
            return false;
        }

        return fingerprint.All(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' || ch == ':');
    }
}
