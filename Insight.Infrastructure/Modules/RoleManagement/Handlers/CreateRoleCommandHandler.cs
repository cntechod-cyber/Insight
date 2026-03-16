using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Application.Modules.RoleManagement.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.RoleManagement.Handlers;

/// <summary>
/// 创建角色命令处理器。
/// </summary>
public sealed class CreateRoleCommandHandler : ICommandHandler<CreateRoleCommand, RoleSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 角色仓储。
    /// </summary>
    private readonly IRepository<RoleDefinition, int> _roleRepository;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化创建角色命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public CreateRoleCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _roleRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<RoleDefinition, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 异步处理创建角色命令。
    /// </summary>
    /// <param name="command">创建角色命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色摘要结果。</returns>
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

        RoleDataScope dataScope = RoleDataScope.Department;
        if (!string.IsNullOrWhiteSpace(command.DataScope) &&
            !Enum.TryParse(command.DataScope.Trim(), true, out dataScope))
        {
            return Result<RoleSummary>.Fail("数据范围参数无效。", "ROLE_DATA_SCOPE_INVALID");
        }

        DateTime utcNow = _timeProvider.UtcNow;
        RoleDefinition entity = new()
        {
            RoleName = normalizedRoleName,
            Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim(),
            Status = RoleStatus.Active,
            DataScope = dataScope,
            CreatedAt = utcNow,
            CreatedBy = "system"
        };
        await _roleRepository.AddAsync(entity, cancellationToken);

        RoleSummary summary = new(entity.RoleName, entity.Status.ToString(), entity.DataScope.ToString(), entity.Description, entity.CreatedAt);
        return Result<RoleSummary>.Success(summary);
    }
}



