using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.UserManagement.Handlers;

/// <summary>
/// 批量禁用用户命令处理器。
/// </summary>
public sealed class BatchDisableUsersCommandHandler : ICommandHandler<BatchDisableUsersCommand, int>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 用户仓储。
    /// </summary>
    private readonly IRepository<UserAccount, int> _userRepository;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化批量禁用用户命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public BatchDisableUsersCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _userRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserAccount, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 执行批量禁用用户操作。
    /// </summary>
    /// <param name="command">批量禁用用户命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>禁用用户数量。</returns>
    public async Task<IResult<int>> HandleAsync(BatchDisableUsersCommand command, CancellationToken cancellationToken = default)
    {
        string[] userIds = command.UserIds
            .Where(userId => !string.IsNullOrWhiteSpace(userId))
            .Select(userId => userId.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (userIds.Length == 0)
        {
            return Result<int>.Fail("用户标识为空。", "USER_IDS_REQUIRED");
        }

        DateTime now = _timeProvider.UtcNow;
        List<UserAccount> entities = await _dbContext.UserAccounts
            .Where(item => userIds.Contains(item.UserId) && !item.IsDeleted)
            .ToListAsync(cancellationToken);
        foreach (UserAccount entity in entities)
        {
            entity.Status = UserStatus.Disabled;
            entity.UpdatedAt = now;
            entity.UpdatedBy = "system";
            await _userRepository.UpdateAsync(entity, cancellationToken);
        }

        int affected = entities.Count;
        return Result<int>.Success(affected);
    }
}



