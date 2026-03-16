using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Application.Modules.RoleManagement.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.RoleManagement.Handlers;

/// <summary>
/// 复制角色命令处理器。
/// </summary>
public sealed class CopyRoleCommandHandler : ICommandHandler<CopyRoleCommand, RoleSummary>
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
    /// 角色权限绑定仓储。
    /// </summary>
    private readonly IRepository<RolePermissionBinding, int> _bindingRepository;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化复制角色命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public CopyRoleCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        var resolvedUnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _roleRepository = resolvedUnitOfWork.GetRepository<RoleDefinition, int>();
        _bindingRepository = resolvedUnitOfWork.GetRepository<RolePermissionBinding, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 异步处理复制角色命令。
    /// </summary>
    /// <param name="command">复制角色命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色摘要结果。</returns>
    public async Task<IResult<RoleSummary>> HandleAsync(CopyRoleCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.SourceRoleName))
        {
            return Result<RoleSummary>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.NewRoleName))
        {
            return Result<RoleSummary>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
        }

        string normalizedSourceName = command.SourceRoleName.Trim();
        string normalizedNewName = command.NewRoleName.Trim();
        if (string.Equals(normalizedSourceName, normalizedNewName, StringComparison.OrdinalIgnoreCase))
        {
            return Result<RoleSummary>.Fail("源角色与目标角色不能相同。", "ROLE_COPY_SAME_NAME");
        }

        RoleDefinition? sourceRole = await _dbContext.RoleDefinitions.FirstOrDefaultAsync(
            item => item.RoleName == normalizedSourceName && !item.IsDeleted,
            cancellationToken);
        if (sourceRole == null)
        {
            return Result<RoleSummary>.Fail("角色不存在。", "ROLE_NOT_FOUND");
        }

        bool targetExists = await _dbContext.RoleDefinitions.AnyAsync(
            item => item.RoleName == normalizedNewName && !item.IsDeleted,
            cancellationToken);
        if (targetExists)
        {
            return Result<RoleSummary>.Fail("角色已存在。", "ROLE_NAME_CONFLICT");
        }

        DateTime utcNow = _timeProvider.UtcNow;
        string? description = command.Description?.Trim();
        RoleDefinition targetRole = new()
        {
            RoleName = normalizedNewName,
            Description = string.IsNullOrWhiteSpace(description) ? sourceRole.Description : description,
            Status = sourceRole.Status,
            DataScope = sourceRole.DataScope,
            CreatedAt = utcNow,
            CreatedBy = "system"
        };
        await _roleRepository.AddAsync(targetRole, cancellationToken);

        List<RolePermissionBinding> sourceBindings = await _dbContext.RolePermissionBindings
            .AsNoTracking()
            .Where(item => item.RoleName == normalizedSourceName && !item.IsDeleted)
            .Select(item => new RolePermissionBinding
            {
                PermissionName = item.PermissionName,
                ResourceId = item.ResourceId
            })
            .ToListAsync(cancellationToken);
        foreach (RolePermissionBinding sourceBinding in sourceBindings)
        {
            await _bindingRepository.AddAsync(new RolePermissionBinding
            {
                RoleName = normalizedNewName,
                PermissionName = sourceBinding.PermissionName,
                ResourceId = sourceBinding.ResourceId,
                CreatedAt = utcNow,
                CreatedBy = "system"
            }, cancellationToken);
        }

        RoleSummary summary = new(
            targetRole.RoleName,
            targetRole.Status.ToString(),
            targetRole.DataScope.ToString(),
            targetRole.Description,
            targetRole.CreatedAt);
        return Result<RoleSummary>.Success(summary);
    }
}



