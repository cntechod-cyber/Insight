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

public sealed class CreateRoleCommandHandler : ICommandHandler<CreateRoleCommand, RoleSummary>
{
    private readonly AppDbContext _dbContext;
    private readonly IRepository<RoleDefinition, int> _roleRepository;

    public CreateRoleCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _roleRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<RoleDefinition, int>();
    }

    public async Task<IResult<RoleSummary>> HandleAsync(CreateRoleCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.RoleName))
        {
            return Result<RoleSummary>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
        }

        string normalizedRoleName = command.RoleName.Trim();
        bool exists = await _dbContext.RoleDefinitions.AnyAsync(
            item => item.RoleName == normalizedRoleName && !item.IsDeleted,
            cancellationToken);
        if (exists)
        {
            return Result<RoleSummary>.Fail("角色已存在。", "ROLE_NAME_CONFLICT");
        }

        DateTime utcNow = DateTime.UtcNow;
        RoleDefinition entity = new()
        {
            RoleName = normalizedRoleName,
            Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim(),
            Status = RoleStatus.Active,
            CreatedAt = utcNow,
            CreatedBy = "system"
        };
        await _roleRepository.AddAsync(entity, cancellationToken);

        RoleSummary summary = new(entity.RoleName, entity.Status.ToString(), entity.Description, entity.CreatedAt);
        return Result<RoleSummary>.Success(summary);
    }
}
