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
/// 创建部门命令处理器。
/// </summary>
public sealed class CreateDepartmentCommandHandler : ICommandHandler<CreateDepartmentCommand, DepartmentSummary>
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
    /// 初始化创建部门命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public CreateDepartmentCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _departmentRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<Department, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 执行创建部门操作。
    /// </summary>
    /// <param name="command">创建部门命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>创建结果。</returns>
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

        DateTime now = _timeProvider.UtcNow;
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



