using Insight.Application.Interfaces;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

public sealed class BatchDisableUsersCommandHandler : ICommandHandler<BatchDisableUsersCommand, int>
{
    private readonly AppDbContext _dbContext;
    private readonly IRepository<UserAccount, int> _userRepository;

    public BatchDisableUsersCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _userRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserAccount, int>();
    }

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

        DateTime now = DateTime.UtcNow;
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
