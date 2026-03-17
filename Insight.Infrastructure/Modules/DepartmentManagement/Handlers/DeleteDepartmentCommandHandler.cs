using Insight.Application.Modules.DepartmentManagement.Commands;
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
/// 删除部门命令处理器。
/// </summary>
public sealed class DeleteDepartmentCommandHandler : ICommandHandler<DeleteDepartmentCommand, bool>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 部门仓储。
    /// </summary>
    private readonly IRepository<Department, int> _departmentRepository;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化删除部门命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public DeleteDepartmentCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _departmentRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<Department, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 执行删除部门操作。
    /// </summary>
    /// <param name="command">删除部门命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除结果。</returns>
    public async Task<IResult<bool>> HandleAsync(DeleteDepartmentCommand command, CancellationToken cancellationToken = default)
    {
        if (command.Id <= 0)
        {
            return Result<bool>.Fail("部门标识无效。", "DEPARTMENT_ID_INVALID");
        }

        Department? entity = await _dbContext.Departments.FirstOrDefaultAsync(
            item => item.Id == command.Id && !item.IsDeleted,
            cancellationToken);
        if (entity == null)
        {
            return Result<bool>.Fail("部门不存在。", "DEPARTMENT_NOT_FOUND");
        }

        bool hasChildren = await _dbContext.Departments.AnyAsync(
            item => item.ParentId == command.Id && !item.IsDeleted,
            cancellationToken);
        if (hasChildren)
        {
            return Result<bool>.Fail("存在子部门，无法删除。", "DEPARTMENT_HAS_CHILDREN");
        }

        bool hasUsers = await _dbContext.UserAccounts.AnyAsync(
            item => item.DepartmentId == command.Id && !item.IsDeleted,
            cancellationToken);
        if (hasUsers)
        {
            return Result<bool>.Fail("部门下仍有关联用户，无法删除。", "DEPARTMENT_HAS_USERS");
        }

        DateTime now = _timeProvider.UtcNow;
        entity.IsActive = false;
        entity.IsDeleted = true;
        entity.DeletedAt = now;
        entity.UpdatedAt = now;
        entity.UpdatedBy = "system";
        await _departmentRepository.UpdateAsync(entity, cancellationToken);
        return Result<bool>.Success(true);
    }
}
