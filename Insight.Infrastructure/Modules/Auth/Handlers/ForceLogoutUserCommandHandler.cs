using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.Auth.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.Auth.Handlers;

/// <summary>
/// 强制用户下线命令处理器。
/// </summary>
public sealed class ForceLogoutUserCommandHandler : ICommandHandler<ForceLogoutUserCommand, bool>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 用户权限会话版本存储。
    /// </summary>
    private readonly IUserPermissionSessionVersionStore _sessionVersionStore;
    /// <summary>
    /// 会话仓储。
    /// </summary>
    private readonly IRepository<UserSession, int> _sessionRepository;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化强制用户下线命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="sessionVersionStore">会话版本存储。</param>
    public ForceLogoutUserCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IUserPermissionSessionVersionStore sessionVersionStore, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _sessionVersionStore = sessionVersionStore ?? throw new ArgumentNullException(nameof(sessionVersionStore));
        _sessionRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserSession, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 执行强制用户下线操作。
    /// </summary>
    /// <param name="command">强制用户下线命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>操作结果。</returns>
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

        DateTime now = _timeProvider.UtcNow;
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
        await _sessionVersionStore.RefreshAsync(userId, "ForceLogout", cancellationToken);
        return Result<bool>.Success(true);
    }
}



