using Insight.Application.Interfaces;
using Insight.Application.Modules.DepartmentManagement.Commands;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

public sealed class DisableDepartmentCommandHandler : ICommandHandler<DisableDepartmentCommand, bool>
{
    private readonly AppDbContext _dbContext;
    private readonly IRepository<Department, int> _departmentRepository;

    public DisableDepartmentCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _departmentRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<Department, int>();
    }

    public async Task<IResult<bool>> HandleAsync(DisableDepartmentCommand command, CancellationToken cancellationToken = default)
    {
        if (command.Id <= 0)
        {
            return Result<bool>.Fail("部门标识无效。", "DEPARTMENT_ID_INVALID");
        }

        var entity = await _dbContext.Departments.FirstOrDefaultAsync(
            item => item.Id == command.Id && !item.IsDeleted,
            cancellationToken);
        if (entity == null)
        {
            return Result<bool>.Fail("部门不存在。", "DEPARTMENT_NOT_FOUND");
        }

        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedBy = "system";
        await _departmentRepository.UpdateAsync(entity, cancellationToken);
        return Result<bool>.Success(true);
    }
}
