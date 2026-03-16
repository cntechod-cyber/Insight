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
    /// 用户权限会话版本存储，用于刷新权限缓存。
    /// </summary>
    private readonly IUserPermissionSessionVersionStore _sessionVersionStore;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化撤销角色权限命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="modulePermissionRegistry">模块权限注册表。</param>
    /// <param name="sessionVersionStore">权限会话版本存储。</param>
    public RevokeRolePermissionCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IModulePermissionRegistry modulePermissionRegistry, IUserPermissionSessionVersionStore sessionVersionStore, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _bindingRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<RolePermissionBinding, int>();
        _modulePermissionRegistry = modulePermissionRegistry ?? throw new ArgumentNullException(nameof(modulePermissionRegistry));
        _sessionVersionStore = sessionVersionStore ?? throw new ArgumentNullException(nameof(sessionVersionStore));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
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
            binding = await _dbContext.RolePermissionBindings
                .Join(
                    _dbContext.PermissionResources.AsNoTracking(),
                    rolePermissionBinding => rolePermissionBinding.ResourceId,
                    permissionResource => (int?)permissionResource.Id,
                    (rolePermissionBinding, permissionResource) => new
                    {
                        Binding = rolePermissionBinding,
                        permissionResource.PermissionName
                    })
                .Where(item =>
                    item.Binding.RoleName == normalizedRoleName
                    && !string.IsNullOrWhiteSpace(item.PermissionName)
                    && item.PermissionName == normalizedPermissionName)
                .Select(item => item.Binding)
                .FirstOrDefaultAsync(cancellationToken);
        }
        if (binding == null)
        {
            return Result<RolePermissionSummary>.Fail("角色权限绑定不存在。", "ROLE_PERMISSION_NOT_FOUND");
        }

        List<RolePermissionBinding> roleBindings = await _dbContext.RolePermissionBindings
            .Where(item => item.RoleName == normalizedRoleName)
            .ToListAsync(cancellationToken);
        await _bindingRepository.DeleteAsync(binding, cancellationToken);
        string[] permissions = await ResolvePermissionNamesAsync(
            roleBindings.Where(item => item.Id != binding.Id).ToList(),
            cancellationToken);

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
            await _sessionVersionStore.RefreshAsync(userId, "RolePermissionRevoked", cancellationToken);
        }
    }

    private async Task<string[]> ResolvePermissionNamesAsync(IReadOnlyCollection<RolePermissionBinding> bindings, CancellationToken cancellationToken)
    {
        int[] resourceIds = bindings
            .Where(item => item.ResourceId.HasValue)
            .Select(item => item.ResourceId!.Value)
            .Distinct()
            .ToArray();
        Dictionary<int, string?> resourcePermissions = resourceIds.Length == 0
            ? new Dictionary<int, string?>()
            : await _dbContext.PermissionResources
                .AsNoTracking()
                .Where(item => resourceIds.Contains(item.Id))
                .ToDictionaryAsync(item => item.Id, item => item.PermissionName, cancellationToken);
        return bindings
            .Select(item =>
                item.ResourceId.HasValue
                && resourcePermissions.TryGetValue(item.ResourceId.Value, out string? permissionName)
                && !string.IsNullOrWhiteSpace(permissionName)
                    ? permissionName!
                    : item.PermissionName)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct()
            .OrderBy(item => item)
            .ToArray();
    }
}



