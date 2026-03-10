using Insight.Application.Interfaces;
using Insight.Application.Modules.Auth.Commands;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

public sealed class ForceLogoutUserCommandHandler : ICommandHandler<ForceLogoutUserCommand, bool>
{
    private readonly AppDbContext _dbContext;
    private readonly IUserPermissionSessionVersionStore _sessionVersionStore;
    private readonly IRepository<UserSession, int> _sessionRepository;

    public ForceLogoutUserCommandHandler(
        AppDbContext dbContext,
        IUnitOfWork unitOfWork,
        IUserPermissionSessionVersionStore sessionVersionStore)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _sessionVersionStore = sessionVersionStore ?? throw new ArgumentNullException(nameof(sessionVersionStore));
        _sessionRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserSession, int>();
    }

    public async Task<IResult<bool>> HandleAsync(ForceLogoutUserCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            return Result<bool>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        string userId = command.UserId.Trim();
        bool userExists = await _dbContext.UserAccounts.AnyAsync(
            item => item.UserId == userId && !item.IsDeleted,
            cancellationToken);
        if (!userExists)
        {
            return Result<bool>.Fail("用户不存在。", "USER_NOT_FOUND");
        }

        DateTime now = DateTime.UtcNow;
        List<UserSession> sessions = await _dbContext.UserSessions
            .Where(item => item.UserId == userId && item.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (UserSession session in sessions)
        {
            session.RevokedAtUtc = now;
            session.UpdatedAt = now;
            session.UpdatedBy = "system";
            await _sessionRepository.UpdateAsync(session, cancellationToken);
        }
        await _sessionVersionStore.RefreshAsync(userId, cancellationToken);
        return Result<bool>.Success(true);
    }
}
