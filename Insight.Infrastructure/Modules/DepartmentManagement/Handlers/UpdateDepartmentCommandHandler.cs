using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.DepartmentManagement.Commands;
using Insight.Application.Modules.DepartmentManagement.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.DepartmentManagement.Handlers;

/// <summary>
/// 更新部门命令处理器。
/// </summary>
public sealed class UpdateDepartmentCommandHandler : ICommandHandler<UpdateDepartmentCommand, DepartmentSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 部门仓储。
    /// </summary>
    private readonly IRepository<Department, int> _departmentRepository;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化更新部门命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public UpdateDepartmentCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _departmentRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<Department, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 执行更新部门操作。
    /// </summary>
    /// <param name="command">更新部门命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新结果。</returns>
    public async Task<IResult<DepartmentSummary>> HandleAsync(UpdateDepartmentCommand command, CancellationToken cancellationToken = default)
    {
        if (command.Id <= 0)
        {
            return Result<DepartmentSummary>.Fail("部门标识无效。", "DEPARTMENT_ID_INVALID");
        }

        if (command.DepartmentCode == null && command.Name == null && command.ParentId == null)
        {
            return Result<DepartmentSummary>.Fail("未提供任何可更新字段。", "DEPARTMENT_UPDATE_EMPTY");
        }

        Department? entity = await _dbContext.Departments.FirstOrDefaultAsync(
            item => item.Id == command.Id && !item.IsDeleted,
            cancellationToken);
        if (entity == null)
        {
            return Result<DepartmentSummary>.Fail("部门不存在。", "DEPARTMENT_NOT_FOUND");
        }

        if (command.DepartmentCode != null)
        {
            string code = command.DepartmentCode.Trim();
            bool codeExists = await _dbContext.Departments.AnyAsync(
                item => item.DepartmentCode == code && item.Id != entity.Id && !item.IsDeleted,
                cancellationToken);
            if (codeExists)
            {
                return Result<DepartmentSummary>.Fail("部门编号已存在。", "DEPARTMENT_CODE_CONFLICT");
            }

            entity.DepartmentCode = code;
        }

        if (command.Name != null)
        {
            entity.Name = command.Name.Trim();
        }

        if (command.ParentId.HasValue)
        {
            if (command.ParentId.Value == entity.Id)
            {
                return Result<DepartmentSummary>.Fail("上级部门不能为自身。", "DEPARTMENT_PARENT_INVALID");
            }

            bool parentExists = await _dbContext.Departments.AnyAsync(
                item => item.Id == command.ParentId.Value && item.IsActive && !item.IsDeleted,
                cancellationToken);
            if (!parentExists)
            {
                return Result<DepartmentSummary>.Fail("上级部门不存在或已禁用。", "DEPARTMENT_PARENT_NOT_FOUND");
            }

            entity.ParentId = command.ParentId.Value;
        }

        entity.UpdatedAt = _timeProvider.UtcNow;
        entity.UpdatedBy = "system";
        await _departmentRepository.UpdateAsync(entity, cancellationToken);
        DepartmentSummary summary = new(entity.Id, entity.DepartmentCode, entity.Name, entity.ParentId, entity.IsActive, entity.CreatedAt);
        return Result<DepartmentSummary>.Success(summary);
    }
}



