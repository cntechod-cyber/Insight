using Insight.Application.Interfaces;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 撤销角色权限命令处理器。
/// </summary>
public sealed class RevokeRolePermissionCommandHandler : ICommandHandler<RevokeRolePermissionCommand, RolePermissionSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 角色权限绑定仓储。
    /// </summary>
    private readonly IRepository<RolePermissionBinding, int> _bindingRepository;
    /// <summary>
    /// 模块权限注册表。
    /// </summary>
    private readonly IModulePermissionRegistry _modulePermissionRegistry;

    /// <summary>
    /// 初始化撤销角色权限命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="modulePermissionRegistry">模块权限注册表。</param>
    public RevokeRolePermissionCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IModulePermissionRegistry modulePermissionRegistry)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _bindingRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<RolePermissionBinding, int>();
        _modulePermissionRegistry = modulePermissionRegistry ?? throw new ArgumentNullException(nameof(modulePermissionRegistry));
    }

    /// <summary>
    /// 异步处理撤销角色权限命令。
    /// </summary>
    /// <param name="command">撤销角色权限命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色权限摘要结果。</returns>
    public async Task<IResult<RolePermissionSummary>> HandleAsync(RevokeRolePermissionCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.RoleName))
        {
            return Result<RolePermissionSummary>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.PermissionName))
        {
            return Result<RolePermissionSummary>.Fail("权限名称不能为空。", "PERMISSION_NAME_REQUIRED");
        }

        string normalizedRoleName = command.RoleName.Trim();
        string normalizedPermissionName = command.PermissionName.Trim();
        bool knownPermission = _modulePermissionRegistry
            .GetAll()
            .Any(definition => string.Equals(definition.Name, normalizedPermissionName, StringComparison.OrdinalIgnoreCase));
        if (!knownPermission)
        {
            return Result<RolePermissionSummary>.Fail("权限不存在。", "PERMISSION_NOT_FOUND");
        }

        RolePermissionBinding? binding = await _dbContext.RolePermissionBindings.FirstOrDefaultAsync(
            item => item.RoleName == normalizedRoleName && item.PermissionName == normalizedPermissionName,
            cancellationToken);
        if (binding == null)
        {
            return Result<RolePermissionSummary>.Fail("角色权限绑定不存在。", "ROLE_PERMISSION_NOT_FOUND");
        }

        await _bindingRepository.DeleteAsync(binding, cancellationToken);

        var permissions = await _dbContext.RolePermissionBindings
            .AsNoTracking()
            .Where(item => item.RoleName == normalizedRoleName && item.PermissionName != normalizedPermissionName)
            .OrderBy(item => item.PermissionName)
            .Select(item => item.PermissionName)
            .ToArrayAsync(cancellationToken);

        return Result<RolePermissionSummary>.Success(
            new RolePermissionSummary(normalizedRoleName, permissions, DateTime.UtcNow));
    }
}
