using Insight.Application.Core.Interfaces;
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
/// 禁用部门命令处理器。
/// </summary>
public sealed class DisableDepartmentCommandHandler : ICommandHandler<DisableDepartmentCommand, bool>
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
    /// 初始化禁用部门命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public DisableDepartmentCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _departmentRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<Department, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 执行禁用部门操作。
    /// </summary>
    /// <param name="command">禁用部门命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>禁用结果。</returns>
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
        entity.UpdatedAt = _timeProvider.UtcNow;
        entity.UpdatedBy = "system";
        await _departmentRepository.UpdateAsync(entity, cancellationToken);
        return Result<bool>.Success(true);
    }
}



