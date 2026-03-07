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
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化系统恢复命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public RecoverSystemCommandHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 执行系统恢复命令。
    /// </summary>
    /// <param name="command">恢复命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>恢复处理结果。</returns>
    public async Task<IResult<SystemRecoverResult>> HandleAsync(RecoverSystemCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.RecoveryToken))
        {
            return Result<SystemRecoverResult>.Fail("恢复令牌不能为空。", "RECOVERY_TOKEN_REQUIRED");
        }

        if (!string.Equals(command.RecoveryToken, "INSIGHT-RECOVER-KEY", StringComparison.Ordinal))
        {
            return Result<SystemRecoverResult>.Fail("恢复令牌无效。", "RECOVERY_TOKEN_INVALID");
        }

        string fingerprint = command.HardwareFingerprint.Trim();
        HardwareProfile? profile = await _dbContext.HardwareProfiles.FirstOrDefaultAsync(
            x => x.Fingerprint == fingerprint,
            cancellationToken);

        DateTime utcNow = DateTime.UtcNow;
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
