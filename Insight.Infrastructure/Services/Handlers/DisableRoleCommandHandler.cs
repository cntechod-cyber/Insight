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

/// <summary>
/// 禁用角色命令处理器。
/// </summary>
public sealed class DisableRoleCommandHandler : ICommandHandler<DisableRoleCommand, RoleSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 角色仓储。
    /// </summary>
    private readonly IRepository<RoleDefinition, int> _roleRepository;

    /// <summary>
    /// 初始化禁用角色命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public DisableRoleCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _roleRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<RoleDefinition, int>();
    }

    /// <summary>
    /// 异步处理禁用角色命令。
    /// </summary>
    /// <param name="command">禁用角色命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色摘要结果。</returns>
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
        entity.UpdatedAt = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow;
        entity.UpdatedBy = "system";
        await _roleRepository.UpdateAsync(entity, cancellationToken);

        RoleSummary summary = new(entity.RoleName, entity.Status.ToString(), entity.DataScope.ToString(), entity.Description, entity.CreatedAt);
        return Result<RoleSummary>.Success(summary);
    }
}
