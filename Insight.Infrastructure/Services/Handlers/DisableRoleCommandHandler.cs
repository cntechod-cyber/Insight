using Insight.Application.Interfaces;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Application.Modules.RoleManagement.Models;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

public sealed class DisableRoleCommandHandler : ICommandHandler<DisableRoleCommand, RoleSummary>
{
    private readonly AppDbContext _dbContext;
    private readonly IRepository<RoleDefinition, int> _roleRepository;

    public DisableRoleCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _roleRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<RoleDefinition, int>();
    }

    public async Task<IResult<RoleSummary>> HandleAsync(DisableRoleCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.RoleName))
        {
            return Result<RoleSummary>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
        }

        string normalizedRoleName = command.RoleName.Trim();
        RoleDefinition? entity = await _dbContext.RoleDefinitions.FirstOrDefaultAsync(
            item => item.RoleName == normalizedRoleName && !item.IsDeleted,
            cancellationToken);
        if (entity == null)
        {
            return Result<RoleSummary>.Fail("角色不存在。", "ROLE_NOT_FOUND");
        }

        entity.Status = RoleStatus.Disabled;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedBy = "system";
        await _roleRepository.UpdateAsync(entity, cancellationToken);

        RoleSummary summary = new(entity.RoleName, entity.Status.ToString(), entity.Description, entity.CreatedAt);
        return Result<RoleSummary>.Success(summary);
    }
}
