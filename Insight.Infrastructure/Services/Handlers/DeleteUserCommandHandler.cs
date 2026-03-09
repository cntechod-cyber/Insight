using Insight.Application.Interfaces;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Models;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

public sealed class DeleteUserCommandHandler : ICommandHandler<DeleteUserCommand, UserSummary>
{
    private readonly AppDbContext _dbContext;
    private readonly IRepository<UserAccount, int> _userRepository;

    public DeleteUserCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _userRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserAccount, int>();
    }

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

        DateTime utcNow = DateTime.UtcNow;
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
