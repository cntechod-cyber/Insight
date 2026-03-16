using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.PermissionManagement.Handlers;

/// <summary>
/// 授予角色权限命令处理器。
/// </summary>
public sealed class GrantRolePermissionCommandHandler : ICommandHandler<GrantRolePermissionCommand, RolePermissionSummary>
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
    /// 用户权限会话版本存储，用于刷新权限缓存。
    /// </summary>
    private readonly IUserPermissionSessionVersionStore _sessionVersionStore;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化授予角色权限命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="modulePermissionRegistry">模块权限注册表。</param>
    /// <param name="sessionVersionStore">权限会话版本存储。</param>
    public GrantRolePermissionCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IModulePermissionRegistry modulePermissionRegistry, IUserPermissionSessionVersionStore sessionVersionStore, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _bindingRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<RolePermissionBinding, int>();
        _modulePermissionRegistry = modulePermissionRegistry ?? throw new ArgumentNullException(nameof(modulePermissionRegistry));
        _sessionVersionStore = sessionVersionStore ?? throw new ArgumentNullException(nameof(sessionVersionStore));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理授予角色权限命令并返回角色权限摘要。
    /// </summary>
    /// <param name="command">授予角色权限命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>处理结果。</returns>
    public async Task<IResult<RolePermissionSummary>> HandleAsync(GrantRolePermissionCommand command, CancellationToken cancellationToken = default)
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

        bool alreadyGranted = await _dbContext.RolePermissionBindings.AnyAsync(
            item => item.RoleName == normalizedRoleName && item.PermissionName == normalizedPermissionName,
            cancellationToken);
        if (!alreadyGranted)
        {
            PermissionResource? resource = await ResolvePermissionResourceAsync(
                normalizedPermissionName,
                cancellationToken);
            await _bindingRepository.AddAsync(new RolePermissionBinding
            {
                RoleName = normalizedRoleName,
                PermissionName = normalizedPermissionName,
                ResourceId = resource?.Id,
                CreatedAt = _timeProvider.UtcNow,
                CreatedBy = "system"
            }, cancellationToken);
        }

        string[] permissions = await QueryRolePermissionsAsync(normalizedRoleName, cancellationToken);
        if (!alreadyGranted && permissions.All(item => !string.Equals(item, normalizedPermissionName, StringComparison.OrdinalIgnoreCase)))
        {
            permissions = permissions.Concat(new[] { normalizedPermissionName }).OrderBy(item => item).ToArray();
        }

        await RefreshRoleSessionsAsync(normalizedRoleName, cancellationToken);
        return Result<RolePermissionSummary>.Success(
            new RolePermissionSummary(normalizedRoleName, permissions, _timeProvider.UtcNow));
    }

    private async Task RefreshRoleSessionsAsync(string roleName, CancellationToken cancellationToken)
    {
        List<string> userIds = await _dbContext.UserAccounts
            .AsNoTracking()
            .Where(user => !user.IsDeleted &&
                           (user.Roles == roleName ||
                            EF.Functions.Like(user.Roles, $"{roleName},%") ||
                            EF.Functions.Like(user.Roles, $"%,{roleName},%") ||
                            EF.Functions.Like(user.Roles, $"%,{roleName}")))
            .Select(user => user.UserId)
            .ToListAsync(cancellationToken);
        foreach (string userId in userIds.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            await _sessionVersionStore.RefreshAsync(userId, "RolePermissionGranted", cancellationToken);
        }
    }

    private async Task<string[]> QueryRolePermissionsAsync(string roleName, CancellationToken cancellationToken)
    {
        return await _dbContext.RolePermissionBindings
            .AsNoTracking()
            .Where(item => item.RoleName == roleName)
            .GroupJoin(
                _dbContext.PermissionResources.AsNoTracking(),
                binding => binding.ResourceId,
                resource => (int?)resource.Id,
                (binding, resources) => new
                {
                    binding.PermissionName,
                    ResourcePermissionName = resources
                        .Select(item => item.PermissionName)
                        .FirstOrDefault()
                })
            .Select(item => string.IsNullOrWhiteSpace(item.ResourcePermissionName)
                ? item.PermissionName
                : item.ResourcePermissionName!)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct()
            .OrderBy(item => item)
            .ToArrayAsync(cancellationToken);
    }

    private async Task<PermissionResource?> ResolvePermissionResourceAsync(string permissionName, CancellationToken cancellationToken)
    {
        return await _dbContext.PermissionResources
            .AsNoTracking()
            .Where(item =>
                !item.IsDeleted
                && !string.IsNullOrWhiteSpace(item.PermissionName)
                && item.PermissionName == permissionName)
            .OrderBy(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}



