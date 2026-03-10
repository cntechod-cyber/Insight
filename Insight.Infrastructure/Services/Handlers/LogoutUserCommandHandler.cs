using Insight.Application.Interfaces;
using Insight.Application.Modules.Auth.Commands;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Cryptography;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

public sealed class LogoutUserCommandHandler : ICommandHandler<LogoutUserCommand, bool>
{
    private readonly AppDbContext _dbContext;
    private readonly IRepository<UserSession, int> _sessionRepository;

    public LogoutUserCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _sessionRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserSession, int>();
    }

    public async Task<IResult<bool>> HandleAsync(LogoutUserCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Token))
        {
            return Result<bool>.Fail("会话令牌不能为空。", "SESSION_TOKEN_REQUIRED");
        }

        string tokenHash = HashHelper.Sha256(command.Token.Trim());
        DateTime now = DateTime.UtcNow;
        UserSession? session = await _dbContext.UserSessions.FirstOrDefaultAsync(
            item => item.TokenHash == tokenHash && item.RevokedAtUtc == null && item.ExpiresAtUtc > now,
            cancellationToken);
        if (session == null)
        {
            return Result<bool>.Fail("会话无效或已失效。", "SESSION_INVALID");
        }

        session.RevokedAtUtc = now;
        session.UpdatedAt = now;
        session.UpdatedBy = "system";
        await _sessionRepository.UpdateAsync(session, cancellationToken);

        return Result<bool>.Success(true);
    }
}
