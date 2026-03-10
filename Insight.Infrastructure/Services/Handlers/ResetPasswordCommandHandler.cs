using Insight.Application.Interfaces;
using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Modules.Auth.Options;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Security;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Cryptography;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Services.Handlers;

public sealed class ResetPasswordCommandHandler : ICommandHandler<ResetPasswordCommand, bool>
{
    private readonly AppDbContext _dbContext;
    private readonly AuthSecurityOptions _options;
    private readonly IRepository<UserAccount, int> _userRepository;
    private readonly IRepository<PasswordResetToken, int> _resetTokenRepository;

    public ResetPasswordCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IOptions<AuthSecurityOptions>? options = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _options = options?.Value ?? new AuthSecurityOptions();
        var resolvedUnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _userRepository = resolvedUnitOfWork.GetRepository<UserAccount, int>();
        _resetTokenRepository = resolvedUnitOfWork.GetRepository<PasswordResetToken, int>();
    }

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
        DateTime now = DateTime.UtcNow;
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
        return Result<bool>.Success(true);
    }
}
