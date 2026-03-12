using Insight.Application.Interfaces;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Enums;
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
/// 批量授予角色权限命令处理器。
/// </summary>
public sealed class BatchGrantRolePermissionsCommandHandler :
    ICommandHandler<BatchGrantRolePermissionsCommand, RolePermissionSummary>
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

    /// <summary>
    /// 初始化批量授予角色权限命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="modulePermissionRegistry">模块权限注册表。</param>
    /// <param name="sessionVersionStore">权限会话版本存储。</param>
    public BatchGrantRolePermissionsCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IModulePermissionRegistry modulePermissionRegistry, IUserPermissionSessionVersionStore sessionVersionStore)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        var resolvedUnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _bindingRepository = resolvedUnitOfWork.GetRepository<RolePermissionBinding, int>();
        _modulePermissionRegistry = modulePermissionRegistry ??
            throw new ArgumentNullException(nameof(modulePermissionRegistry));
        _sessionVersionStore = sessionVersionStore ?? throw new ArgumentNullException(nameof(sessionVersionStore));
    }

    /// <summary>
    /// 批量授予角色权限并返回最新权限摘要。
    /// </summary>
    /// <param name="command">批量授予角色权限命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色权限摘要结果。</returns>
    public async Task<IResult<RolePermissionSummary>> HandleAsync(BatchGrantRolePermissionsCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.RoleName))
        {
            return Result<RolePermissionSummary>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
        }

        string normalizedRoleName = command.RoleName.Trim();
        if (!Enum.IsDefined(command.Mode))
        {
            return Result<RolePermissionSummary>.Fail("分配模式不支持。", "MODE_NOT_SUPPORTED");
        }

        string[] normalizedPermissions = NormalizePermissions(command.PermissionNames);
        string[] normalizedResourceKeys = NormalizeResourceKeys(command.ResourceKeys);
        string[] permissionsFromResources;
        try
        {
            permissionsFromResources = await ResolvePermissionsFromResourcesAsync(
                normalizedResourceKeys,
                cancellationToken);
        }
        catch (InvalidOperationException ex) when (string.Equals(ex.Message, "RESOURCE_NOT_FOUND", StringComparison.Ordinal))
        {
            return Result<RolePermissionSummary>.Fail("资源不存在。", "RESOURCE_NOT_FOUND");
        }
        HashSet<string> knownPermissions = _modulePermissionRegistry
            .GetAll()
            .Select(definition => definition.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        string? unknownInputPermission = normalizedPermissions.FirstOrDefault(
            permission => !knownPermissions.Contains(permission));
        if (unknownInputPermission != null)
        {
            return Result<RolePermissionSummary>.Fail("权限不存在。", "PERMISSION_NOT_FOUND");
        }
        if (normalizedResourceKeys.Length > 0 && permissionsFromResources.Length == 0)
        {
            return Result<RolePermissionSummary>.Fail("资源范围内未找到可分配权限。", "RESOURCE_SCOPE_EMPTY");
        }

        string[] incomingPermissionNames = normalizedPermissions
            .Concat(permissionsFromResources)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (command.InverseSelection)
        {
            if (normalizedResourceKeys.Length == 0)
            {
                return Result<RolePermissionSummary>.Fail("反选需要提供资源范围。", "RESOURCE_SCOPE_REQUIRED");
            }

            incomingPermissionNames = permissionsFromResources
                .Except(normalizedPermissions, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        if (incomingPermissionNames.Length > 0)
        {
            string? unknown = incomingPermissionNames.FirstOrDefault(
                permission => !knownPermissions.Contains(permission));
            if (unknown != null)
            {
                return Result<RolePermissionSummary>.Fail("权限不存在。", "PERMISSION_NOT_FOUND");
            }
        }

        List<RolePermissionBinding> existingBindings = await _dbContext.RolePermissionBindings
            .Where(item => item.RoleName == normalizedRoleName)
            .ToListAsync(cancellationToken);
        HashSet<string> existingPermissions = existingBindings
            .Select(item => item.PermissionName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> incomingPermissionSet = incomingPermissionNames
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> resourceIdByPermission = await _dbContext.PermissionResources
            .AsNoTracking()
            .Where(item =>
                !item.IsDeleted
                && !string.IsNullOrWhiteSpace(item.PermissionName)
                && incomingPermissionSet.Contains(item.PermissionName))
            .ToDictionaryAsync(item => item.PermissionName!, item => item.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        IReadOnlyCollection<string> finalPermissions;
        switch (command.Mode)
        {
            case PermissionGrantMode.Replace:
                await ApplyReplaceModeAsync(
                    normalizedRoleName,
                    existingBindings,
                    incomingPermissionSet,
                    existingPermissions,
                    resourceIdByPermission,
                    cancellationToken);
                finalPermissions = incomingPermissionNames
                    .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                break;
            case PermissionGrantMode.Add:
                await ApplyAddModeAsync(
                    normalizedRoleName,
                    existingBindings,
                    incomingPermissionSet,
                    existingPermissions,
                    resourceIdByPermission,
                    cancellationToken);
                finalPermissions = existingPermissions
                    .Concat(incomingPermissionNames)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                break;
            case PermissionGrantMode.Remove:
                await ApplyRemoveModeAsync(
                    existingBindings,
                    incomingPermissionSet,
                    cancellationToken);
                finalPermissions = existingPermissions
                    .Where(item => !incomingPermissionSet.Contains(item))
                    .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                break;
            default:
                return Result<RolePermissionSummary>.Fail("分配模式不支持。", "MODE_NOT_SUPPORTED");
        }

        await RefreshRoleSessionsAsync(normalizedRoleName, cancellationToken);
        return Result<RolePermissionSummary>.Success(
            new RolePermissionSummary(normalizedRoleName, finalPermissions, global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow));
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
            await _sessionVersionStore.RefreshAsync(userId, "RolePermissionsBatchUpdated", cancellationToken);
        }
    }

    private async Task ApplyReplaceModeAsync(string roleName, IReadOnlyCollection<RolePermissionBinding> existingBindings, IReadOnlySet<string> incomingPermissionSet, IReadOnlySet<string> existingPermissions, IReadOnlyDictionary<string, int> resourceIdByPermission, CancellationToken cancellationToken)
    {
        foreach (RolePermissionBinding binding in existingBindings.Where(
                     item => !incomingPermissionSet.Contains(item.PermissionName)))
        {
            await _bindingRepository.DeleteAsync(binding, cancellationToken);
        }

        foreach (RolePermissionBinding binding in existingBindings.Where(
                     item => incomingPermissionSet.Contains(item.PermissionName) && !item.ResourceId.HasValue))
        {
            if (resourceIdByPermission.TryGetValue(binding.PermissionName, out int resourceId))
            {
                binding.ResourceId = resourceId;
                binding.UpdatedAt = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow;
                binding.UpdatedBy = "system";
            }
        }

        foreach (string permission in incomingPermissionSet.Where(item => !existingPermissions.Contains(item)))
        {
            resourceIdByPermission.TryGetValue(permission, out int resourceId);
            await _bindingRepository.AddAsync(new RolePermissionBinding
            {
                RoleName = roleName,
                PermissionName = permission,
                ResourceId = resourceId == 0 ? null : resourceId,
                CreatedAt = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow,
                CreatedBy = "system"
            }, cancellationToken);
        }
    }

    private async Task ApplyAddModeAsync(string roleName, IReadOnlyCollection<RolePermissionBinding> existingBindings, IReadOnlySet<string> incomingPermissionSet, IReadOnlySet<string> existingPermissions, IReadOnlyDictionary<string, int> resourceIdByPermission, CancellationToken cancellationToken)
    {
        foreach (RolePermissionBinding binding in existingBindings.Where(
                     item => incomingPermissionSet.Contains(item.PermissionName) && !item.ResourceId.HasValue))
        {
            if (resourceIdByPermission.TryGetValue(binding.PermissionName, out int resourceId))
            {
                binding.ResourceId = resourceId;
                binding.UpdatedAt = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow;
                binding.UpdatedBy = "system";
            }
        }

        foreach (string permission in incomingPermissionSet.Where(item => !existingPermissions.Contains(item)))
        {
            resourceIdByPermission.TryGetValue(permission, out int resourceId);
            await _bindingRepository.AddAsync(new RolePermissionBinding
            {
                RoleName = roleName,
                PermissionName = permission,
                ResourceId = resourceId == 0 ? null : resourceId,
                CreatedAt = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow,
                CreatedBy = "system"
            }, cancellationToken);
        }
    }

    private async Task ApplyRemoveModeAsync(IReadOnlyCollection<RolePermissionBinding> existingBindings, IReadOnlySet<string> incomingPermissionSet, CancellationToken cancellationToken)
    {
        foreach (RolePermissionBinding binding in existingBindings.Where(
                     item => incomingPermissionSet.Contains(item.PermissionName)))
        {
            await _bindingRepository.DeleteAsync(binding, cancellationToken);
        }
    }

    /// <summary>
    /// 规范化权限名称集合。
    /// </summary>
    /// <param name="permissionNames">原始权限名称集合。</param>
    /// <returns>规范化后的权限名称数组。</returns>
    private static string[] NormalizePermissions(IReadOnlyCollection<string>? permissionNames)
    {
        if (permissionNames == null || permissionNames.Count == 0)
        {
            return Array.Empty<string>();
        }

        return permissionNames
            .Select(item => item?.Trim())
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(item => item!)
            .ToArray();
    }

    private static string[] NormalizeResourceKeys(IReadOnlyCollection<string>? resourceKeys)
    {
        if (resourceKeys == null || resourceKeys.Count == 0)
        {
            return Array.Empty<string>();
        }

        return resourceKeys
            .Select(item => item?.Trim())
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(item => item!)
            .ToArray();
    }

    private async Task<string[]> ResolvePermissionsFromResourcesAsync(IReadOnlyCollection<string> resourceKeys, CancellationToken cancellationToken)
    {
        if (resourceKeys.Count == 0)
        {
            return Array.Empty<string>();
        }

        List<PermissionResource> resources = await _dbContext.PermissionResources
            .AsNoTracking()
            .Where(item => !item.IsDeleted)
            .ToListAsync(cancellationToken);
        Dictionary<string, PermissionResource> resourcesByKey = resources
            .ToDictionary(item => item.ResourceKey, StringComparer.OrdinalIgnoreCase);
        string? missingKey = resourceKeys.FirstOrDefault(item => !resourcesByKey.ContainsKey(item));
        if (missingKey != null)
        {
            throw new InvalidOperationException("RESOURCE_NOT_FOUND");
        }

        Dictionary<int, List<PermissionResource>> childrenByParent = resources
            .Where(item => item.ParentId.HasValue)
            .GroupBy(item => item.ParentId!.Value)
            .ToDictionary(group => group.Key, group => group.ToList());
        Queue<int> queue = new(resourceKeys.Select(item => resourcesByKey[item].Id));
        HashSet<int> visited = new();
        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            if (!visited.Add(current))
            {
                continue;
            }

            if (!childrenByParent.TryGetValue(current, out List<PermissionResource>? children))
            {
                continue;
            }

            foreach (PermissionResource child in children)
            {
                queue.Enqueue(child.Id);
            }
        }

        return resources
            .Where(item => visited.Contains(item.Id) && !string.IsNullOrWhiteSpace(item.PermissionName))
            .Select(item => item.PermissionName!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

}
