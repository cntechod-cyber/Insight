using Insight.Application.Interfaces;
using Insight.Application.Modules.DepartmentManagement.Commands;
using Insight.Application.Modules.DepartmentManagement.Models;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

public sealed class CreateDepartmentCommandHandler : ICommandHandler<CreateDepartmentCommand, DepartmentSummary>
{
    private readonly AppDbContext _dbContext;
    private readonly IRepository<Department, int> _departmentRepository;

    public CreateDepartmentCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _departmentRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<Department, int>();
    }

    public async Task<IResult<DepartmentSummary>> HandleAsync(CreateDepartmentCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.DepartmentCode) || string.IsNullOrWhiteSpace(command.Name))
        {
            return Result<DepartmentSummary>.Fail("部门编号或名称不能为空。", "DEPARTMENT_REQUIRED");
        }

        string code = command.DepartmentCode.Trim();
        bool codeExists = await _dbContext.Departments.AnyAsync(
            item => item.DepartmentCode == code && !item.IsDeleted,
            cancellationToken);
        if (codeExists)
        {
            return Result<DepartmentSummary>.Fail("部门编号已存在。", "DEPARTMENT_CODE_CONFLICT");
        }

        if (command.ParentId.HasValue)
        {
            bool parentExists = await _dbContext.Departments.AnyAsync(
                item => item.Id == command.ParentId.Value && item.IsActive && !item.IsDeleted,
                cancellationToken);
            if (!parentExists)
            {
                return Result<DepartmentSummary>.Fail("上级部门不存在或已禁用。", "DEPARTMENT_PARENT_NOT_FOUND");
            }
        }

        DateTime now = DateTime.UtcNow;
        Department entity = new()
        {
            DepartmentCode = code,
            Name = command.Name.Trim(),
            ParentId = command.ParentId,
            IsActive = true,
            CreatedAt = now,
            CreatedBy = "system"
        };
        await _departmentRepository.AddAsync(entity, cancellationToken);

        DepartmentSummary summary = new(entity.Id, entity.DepartmentCode, entity.Name, entity.ParentId, entity.IsActive, entity.CreatedAt);
        return Result<DepartmentSummary>.Success(summary);
    }
}
