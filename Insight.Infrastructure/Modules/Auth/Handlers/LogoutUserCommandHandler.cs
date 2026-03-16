using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.Auth.Commands;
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

namespace Insight.Infrastructure.Modules.Auth.Handlers;

/// <summary>
/// 注销用户会话命令处理器。
/// </summary>
public sealed class LogoutUserCommandHandler : ICommandHandler<LogoutUserCommand, bool>
{
    /// <summary>
    /// 数据库上下文，用于读取会话信息。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 会话仓储。
    /// </summary>
    private readonly IRepository<UserSession, int> _sessionRepository;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化注销用户会话处理器。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public LogoutUserCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _sessionRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserSession, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理注销用户会话命令。
    /// </summary>
    /// <param name="command">注销用户会话命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>注销结果。</returns>
    public async Task<IResult<bool>> HandleAsync(LogoutUserCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Token))
        {
            return Result<bool>.Fail("会话令牌不能为空。", "SESSION_TOKEN_REQUIRED");
        }

        string tokenHash = HashHelper.Sha256(command.Token.Trim());
        DateTime now = _timeProvider.UtcNow;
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



