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
/// 更新角色命令处理器。
/// </summary>
public sealed class UpdateRoleCommandHandler : ICommandHandler<UpdateRoleCommand, RoleSummary>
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
    /// 初始化更新角色命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public UpdateRoleCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        var resolvedUnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _roleRepository = resolvedUnitOfWork.GetRepository<RoleDefinition, int>();
        _bindingRepository = resolvedUnitOfWork.GetRepository<RolePermissionBinding, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 异步处理更新角色命令。
    /// </summary>
    /// <param name="command">更新角色命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色摘要结果。</returns>
    public async Task<IResult<RoleSummary>> HandleAsync(UpdateRoleCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.RoleName))
        {
            return Result<RoleSummary>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
        }

        if (command.NewRoleName == null && command.Description == null && command.DataScope == null)
        {
            return Result<RoleSummary>.Fail("未提供任何可更新字段。", "ROLE_UPDATE_EMPTY");
        }

        string normalizedRoleName = command.RoleName.Trim();
        RoleDefinition? entity = await _dbContext.RoleDefinitions.FirstOrDefaultAsync(
            item => item.RoleName == normalizedRoleName && !item.IsDeleted,
            cancellationToken);
        if (entity == null)
        {
            return Result<RoleSummary>.Fail("角色不存在。", "ROLE_NOT_FOUND");
        }

        string? normalizedNewRoleName = null;
        if (command.NewRoleName != null)
        {
            normalizedNewRoleName = command.NewRoleName.Trim();
            if (string.IsNullOrWhiteSpace(normalizedNewRoleName))
            {
                return Result<RoleSummary>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
            }

            if (string.Equals(normalizedNewRoleName, normalizedRoleName, StringComparison.OrdinalIgnoreCase))
            {
                normalizedNewRoleName = null;
            }
            else
            {
                bool exists = await _dbContext.RoleDefinitions.AnyAsync(
                    item => item.RoleName == normalizedNewRoleName && !item.IsDeleted,
                    cancellationToken);
                if (exists)
                {
                    return Result<RoleSummary>.Fail("角色已存在。", "ROLE_NAME_CONFLICT");
                }
            }
        }

        bool hasDescriptionChange = command.Description != null;
        bool hasDataScopeChange = command.DataScope != null;
        if (normalizedNewRoleName == null && !hasDescriptionChange && !hasDataScopeChange)
        {
            return Result<RoleSummary>.Fail("未提供任何可更新字段。", "ROLE_UPDATE_EMPTY");
        }

        if (hasDescriptionChange)
        {
            string trimmed = command.Description?.Trim() ?? string.Empty;
            entity.Description = string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
        }

        if (hasDataScopeChange)
        {
            string normalizedDataScope = command.DataScope?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalizedDataScope) ||
                !Enum.TryParse(normalizedDataScope, true, out RoleDataScope parsedDataScope))
            {
                return Result<RoleSummary>.Fail("数据范围参数无效。", "ROLE_DATA_SCOPE_INVALID");
            }

            entity.DataScope = parsedDataScope;
        }

        if (normalizedNewRoleName != null)
        {
            await UpdateRoleBindingsAsync(normalizedRoleName, normalizedNewRoleName, cancellationToken);
            await UpdateUserRolesAsync(normalizedRoleName, normalizedNewRoleName, cancellationToken);
            entity.RoleName = normalizedNewRoleName;
        }

        entity.UpdatedAt = _timeProvider.UtcNow;
        entity.UpdatedBy = "system";
        await _roleRepository.UpdateAsync(entity, cancellationToken);

        RoleSummary summary = new(entity.RoleName, entity.Status.ToString(), entity.DataScope.ToString(), entity.Description, entity.CreatedAt);
        return Result<RoleSummary>.Success(summary);
    }

    private async Task UpdateRoleBindingsAsync(string oldRoleName, string newRoleName, CancellationToken cancellationToken)
    {
        HashSet<string> existingPermissions = await _dbContext.RolePermissionBindings
            .AsNoTracking()
            .Where(item => item.RoleName == newRoleName)
            .Select(item => item.PermissionName)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        List<RolePermissionBinding> bindings = await _dbContext.RolePermissionBindings
            .Where(item => item.RoleName == oldRoleName)
            .ToListAsync(cancellationToken);

        foreach (RolePermissionBinding binding in bindings)
        {
            if (existingPermissions.Contains(binding.PermissionName))
            {
                await _bindingRepository.DeleteAsync(binding, cancellationToken);
                continue;
            }

            binding.RoleName = newRoleName;
        }
    }

    private async Task UpdateUserRolesAsync(string oldRoleName, string newRoleName, CancellationToken cancellationToken)
    {
        List<UserAccount> users = await _dbContext.UserAccounts
            .Where(user => !user.IsDeleted &&
                           (user.Roles == oldRoleName ||
                            EF.Functions.Like(user.Roles, $"{oldRoleName},%") ||
                            EF.Functions.Like(user.Roles, $"%,{oldRoleName},%") ||
                            EF.Functions.Like(user.Roles, $"%,{oldRoleName}")))
            .ToListAsync(cancellationToken);

        foreach (UserAccount user in users)
        {
            user.Roles = ReplaceRole(user.Roles, oldRoleName, newRoleName);
            user.UpdatedAt = _timeProvider.UtcNow;
            user.UpdatedBy = "system";
        }
    }

    private static string ReplaceRole(string serializedRoles, string oldRoleName, string newRoleName)
    {
        IReadOnlyCollection<string> roles = serializedRoles
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => string.Equals(role, oldRoleName, StringComparison.OrdinalIgnoreCase) ? newRoleName : role)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return string.Join(",", roles);
    }
}



