using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Models;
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
/// 删除用户命令处理器。
/// </summary>
public sealed class DeleteUserCommandHandler : ICommandHandler<DeleteUserCommand, UserSummary>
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
    /// 初始化删除用户命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public DeleteUserCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _userRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserAccount, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 异步处理删除用户命令。
    /// </summary>
    /// <param name="command">删除用户命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>用户摘要结果。</returns>
    public async Task<IResult<UserSummary>> HandleAsync(DeleteUserCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            return Result<UserSummary>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        string normalizedUserId = command.UserId.Trim();
        UserAccount? entity = await _dbContext.UserAccounts.FirstOrDefaultAsync(
            item => item.UserId == normalizedUserId && !item.IsDeleted,
            cancellationToken);
        if (entity == null)
        {
            return Result<UserSummary>.Fail("用户不存在。", "USER_NOT_FOUND");
        }

        DateTime utcNow = _timeProvider.UtcNow;
        entity.Status = UserStatus.Disabled;
        entity.IsDeleted = true;
        entity.DeletedAt = utcNow;
        entity.UpdatedAt = utcNow;
        entity.UpdatedBy = "system";
        await _userRepository.UpdateAsync(entity, cancellationToken);

        UserSummary summary = new(
            entity.UserId,
            entity.DisplayName,
            entity.Email,
            entity.Status.ToString(),
            DeserializeRoles(entity.Roles),
            entity.CreatedAt);
        return Result<UserSummary>.Success(summary);
    }

    private static IReadOnlyCollection<string> DeserializeRoles(string serializedRoles)
    {
        if (string.IsNullOrWhiteSpace(serializedRoles))
        {
            return Array.Empty<string>();
        }

        return serializedRoles
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}



