using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Application.Core.Validation;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Cryptography;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 受保护的系统恢复命令处理器。
/// </summary>
public class RecoverSystemCommandHandler : ICommandHandler<RecoverSystemCommand, SystemRecoverResult>
{
    /// <summary>
    /// 管理员密钥允许的最大失败次数。
    /// </summary>
    private const int MaxAdminKeyFailures = 5;

    /// <summary>
    /// 恢复流程锁过期时间。
    /// </summary>
    private static readonly TimeSpan RecoverFlowLockExpiry = TimeSpan.FromSeconds(15);

    /// <summary>
    /// 恢复流程锁等待时间。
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

    /// <summary>
    /// 硬件画像仓储。
    /// </summary>
    private readonly IRepository<HardwareProfile, int> _hardwareProfileRepository;

    /// <summary>
    /// 恢复令牌仓储。
    /// </summary>
    private readonly IRepository<RecoveryToken, int> _recoveryTokenRepository;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 服务端硬件检测器。
    /// </summary>
    private readonly IServerHardwareDetector? _hardwareDetector;

    /// <summary>
    /// 系统保护信号接收接口。
    /// </summary>
    private readonly ISystemProtectionSignalSink? _systemProtectionSignalSink;

    /// <summary>
    /// 初始化系统恢复命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="adminKeyService">管理员密钥校验服务。</param>
    /// <param name="failureCounter">失败计数器。</param>
    /// <param name="distributedLock">分布式锁服务。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="hardwareDetector">服务端硬件检测器。</param>
    /// <param name="timeProvider">时间提供器。</param>
    /// <param name="systemProtectionSignalSink">系统保护信号接收接口。</param>
    public RecoverSystemCommandHandler(
        AppDbContext dbContext,
        IAdminKeyService adminKeyService,
        IFailureCounter failureCounter,
        IDistributedLock distributedLock,
        IUnitOfWork unitOfWork,
        IServerHardwareDetector? hardwareDetector = null,
        ITimeProvider? timeProvider = null,
        ISystemProtectionSignalSink? systemProtectionSignalSink = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _adminKeyService = adminKeyService ?? throw new ArgumentNullException(nameof(adminKeyService));
        _failureCounter = failureCounter ?? throw new ArgumentNullException(nameof(failureCounter));
        _distributedLock = distributedLock ?? throw new ArgumentNullException(nameof(distributedLock));
        IUnitOfWork nonNullUnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _hardwareProfileRepository = nonNullUnitOfWork.GetRepository<HardwareProfile, int>();
        _recoveryTokenRepository = nonNullUnitOfWork.GetRepository<RecoveryToken, int>();
        _hardwareDetector = hardwareDetector;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        _systemProtectionSignalSink = systemProtectionSignalSink;
    }

    /// <summary>
    /// 处理系统恢复命令并返回结果。
    /// </summary>
    /// <param name="command">恢复命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>恢复结果。</returns>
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

        if (_hardwareDetector == null)
        {
            return Result<SystemRecoverResult>.Fail("服务端硬件检测器不可用。", "SERVER_HARDWARE_DETECTOR_UNAVAILABLE");
        }

        ServerHardwareSnapshot hardwareSnapshot = await _hardwareDetector.CaptureHardwareStateAsync(cancellationToken);
        string? fingerprint = hardwareSnapshot.Fingerprint;
        if (string.IsNullOrWhiteSpace(fingerprint))
        {
            return Result<SystemRecoverResult>.Fail("硬件指纹不能为空。", "HARDWARE_FINGERPRINT_REQUIRED");
        }

        string normalizedAdminKey = command.AdminKey.Trim();
        DateTime utcNow = _timeProvider.UtcNow;
        string normalizedToken = command.RecoveryToken.Trim();
        string tokenHash = HashHelper.Sha256(normalizedToken);
        fingerprint = fingerprint.Trim();
        if (!InputFormatValidator.IsValidRecoveryToken(normalizedToken))
        {
            return Result<SystemRecoverResult>.Fail("恢复令牌格式无效。", "RECOVERY_TOKEN_INVALID_FORMAT");
        }

        if (!InputFormatValidator.IsValidHardwareFingerprint(fingerprint))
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
            await ReportProtectionSignalAsync("recover_flow_busy", "系统恢复流程锁竞争导致恢复请求排队。", 2, cancellationToken);
            return Result<SystemRecoverResult>.Fail("系统恢复请求正在处理中，请稍后重试。", "RECOVERY_IN_PROGRESS");
        }

        long currentFailures = await _failureCounter.GetAsync(failureKey, cancellationToken);
        if (currentFailures >= MaxAdminKeyFailures)
        {
            await ReportProtectionSignalAsync("admin_key_locked", "管理员密钥失败次数达到锁定阈值。", 1, cancellationToken);
            return Result<SystemRecoverResult>.Fail("管理员密钥尝试次数过多，请稍后再试。", "ADMIN_KEY_LOCKED");
        }

        bool adminKeyValid = await _adminKeyService.ValidateAsync(normalizedAdminKey, cancellationToken);
        if (!adminKeyValid)
        {
            long failures = await _failureCounter.IncrementAsync(failureKey, cancellationToken);
            if (failures >= MaxAdminKeyFailures)
            {
                await ReportProtectionSignalAsync("admin_key_locked", "管理员密钥失败次数达到锁定阈值。", 1, cancellationToken);
                return Result<SystemRecoverResult>.Fail("管理员密钥尝试次数过多，请稍后再试。", "ADMIN_KEY_LOCKED");
            }

            await ReportProtectionSignalAsync("admin_key_invalid", "管理员密钥校验失败。", MaxAdminKeyFailures, cancellationToken);
            return Result<SystemRecoverResult>.Fail("管理员密钥无效。", "ADMIN_KEY_INVALID");
        }

        bool consumed = await ConsumeRecoveryTokenAsync(tokenHash, utcNow, cancellationToken);
        if (!consumed)
        {
            await ReportProtectionSignalAsync("recovery_token_invalid", "恢复令牌无效、已过期或已被消费。", 3, cancellationToken);
            return Result<SystemRecoverResult>.Fail("恢复令牌无效或已过期。", "RECOVERY_TOKEN_INVALID");
        }

        await _failureCounter.ResetAsync(failureKey, cancellationToken);

        HardwareProfile? profile = await _dbContext.HardwareProfiles.FirstOrDefaultAsync(
            item => item.Fingerprint == fingerprint,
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
    /// 消费恢复令牌，确保同一令牌只能使用一次。
    /// </summary>
    /// <param name="tokenHash">恢复令牌哈希值。</param>
    /// <param name="utcNow">当前 UTC 时间。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>令牌是否成功被消费。</returns>
    private async Task<bool> ConsumeRecoveryTokenAsync(string tokenHash, DateTime utcNow, CancellationToken cancellationToken)
    {
        if (!string.Equals(_dbContext.Database.ProviderName, "Microsoft.EntityFrameworkCore.InMemory", StringComparison.Ordinal))
        {
            int affectedRows = await _dbContext.RecoveryTokens
                .Where(item => item.TokenHash == tokenHash && item.ConsumedAt == null && item.ExpiresAt > utcNow)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.ConsumedAt, utcNow)
                        .SetProperty(item => item.ConsumedBy, "system")
                        .SetProperty(item => item.UpdatedAt, utcNow)
                        .SetProperty(item => item.UpdatedBy, "system"),
                    cancellationToken);
            return affectedRows > 0;
        }

        string lockResource = $"recover-token:{tokenHash}";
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
            item => item.TokenHash == tokenHash && item.ConsumedAt == null && item.ExpiresAt > utcNow,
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

    /// <summary>
    /// 上报恢复流程相关的系统保护信号。
    /// </summary>
    /// <param name="signalName">信号名称。</param>
    /// <param name="reason">信号原因。</param>
    /// <param name="threshold">触发阈值。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task ReportProtectionSignalAsync(string signalName, string reason, int threshold, CancellationToken cancellationToken)
    {
        if (_systemProtectionSignalSink == null)
        {
            return;
        }

        await _systemProtectionSignalSink.ReportAsync(
            new SystemProtectionSignal(
                "system-recover",
                signalName,
                reason,
                global::Insight.Models.Enums.SystemProtectionMode.Recovery,
                threshold,
                _timeProvider.UtcNow),
            cancellationToken);
    }
}
