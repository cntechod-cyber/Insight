using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Modules.Auth.Options;
using Insight.Application.Modules.PermissionManagement.Interfaces;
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
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Modules.Auth.Handlers;

/// <summary>
/// 重置密码命令处理器。
/// </summary>
public sealed class ResetPasswordCommandHandler : ICommandHandler<ResetPasswordCommand, bool>
{
    /// <summary>
    /// 数据库上下文，用于读取用户数据。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 认证安全配置。
    /// </summary>
    private readonly AuthSecurityOptions _options;
    /// <summary>
    /// 用户仓储。
    /// </summary>
    private readonly IRepository<UserAccount, int> _userRepository;
    /// <summary>
    /// 密码重置令牌仓储。
    /// </summary>
    private readonly IRepository<PasswordResetToken, int> _resetTokenRepository;
    /// <summary>
    /// 用户会话仓储。
    /// </summary>
    private readonly IRepository<UserSession, int> _sessionRepository;
    /// <summary>
    /// 用户权限会话版本存储。
    /// </summary>
    private readonly IUserPermissionSessionVersionStore _sessionVersionStore;
    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化重置密码命令处理器。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="sessionVersionStore">用户权限会话版本存储。</param>
    /// <param name="options">认证安全配置。</param>
    public ResetPasswordCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IUserPermissionSessionVersionStore sessionVersionStore, IOptions<AuthSecurityOptions>? options = null, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _options = options?.Value ?? new AuthSecurityOptions();
        _sessionVersionStore = sessionVersionStore ?? throw new ArgumentNullException(nameof(sessionVersionStore));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        var resolvedUnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _userRepository = resolvedUnitOfWork.GetRepository<UserAccount, int>();
        _resetTokenRepository = resolvedUnitOfWork.GetRepository<PasswordResetToken, int>();
        _sessionRepository = resolvedUnitOfWork.GetRepository<UserSession, int>();
    }

    /// <summary>
    /// 处理重置密码命令。
    /// </summary>
    /// <param name="command">重置密码命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>重置结果。</returns>
    public async Task<IResult<bool>> HandleAsync(ResetPasswordCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId) || string.IsNullOrWhiteSpace(command.Token))
        {
            return Result<bool>.Fail("重置参数不能为空。", "RESET_REQUIRED");
        }

        if (!PasswordPolicy.IsValid(command.NewPassword, _options))
        {
            return Result<bool>.Fail("密码强度不足。", "PASSWORD_WEAK");
        }

        string userId = command.UserId.Trim();
        UserAccount? user = await _dbContext.UserAccounts.FirstOrDefaultAsync(
            item => item.UserId == userId && !item.IsDeleted,
            cancellationToken);
        if (user == null)
        {
            return Result<bool>.Fail("用户不存在。", "USER_NOT_FOUND");
        }

        string tokenHash = HashHelper.Sha256(command.Token.Trim());
        DateTime now = _timeProvider.UtcNow;
        PasswordResetToken? token = await _dbContext.PasswordResetTokens.FirstOrDefaultAsync(
            item => item.UserId == userId && item.TokenHash == tokenHash && item.ConsumedAtUtc == null,
            cancellationToken);
        if (token == null || token.ExpiresAtUtc <= now)
        {
            return Result<bool>.Fail("重置令牌无效或已过期。", "RESET_TOKEN_INVALID");
        }

        string salt = HashHelper.GenerateSalt(16);
        string hash = HashHelper.HashPassword(command.NewPassword, salt);
        user.PasswordSalt = salt;
        user.PasswordHash = hash;
        user.FailedLoginCount = 0;
        user.LockedUntilUtc = null;
        user.UpdatedAt = now;
        user.UpdatedBy = "system";

        token.ConsumedAtUtc = now;
        token.UpdatedAt = now;
        token.UpdatedBy = "system";

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _resetTokenRepository.UpdateAsync(token, cancellationToken);

        List<UserSession> activeSessions = await _dbContext.UserSessions
            .Where(item => item.UserId == userId && item.RevokedAtUtc == null && item.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken);
        foreach (UserSession session in activeSessions)
        {
            session.RevokedAtUtc = now;
            session.UpdatedAt = now;
            session.UpdatedBy = "system";
            await _sessionRepository.UpdateAsync(session, cancellationToken);
        }

        await _sessionVersionStore.RefreshAsync(userId, "PasswordReset", cancellationToken);
        return Result<bool>.Success(true);
    }
}
