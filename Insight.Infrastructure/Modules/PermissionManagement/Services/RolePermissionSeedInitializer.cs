using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Insight.Infrastructure.Modules.PermissionManagement.Services;

/// <summary>
/// 角色权限初始化器。
/// </summary>
public sealed class RolePermissionSeedInitializer
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 角色权限绑定仓储。
    /// </summary>
    private readonly IRepository<RolePermissionBinding, int> _rolePermissionRepository;
    /// <summary>
    /// 角色定义仓储。
    /// </summary>
    private readonly IRepository<RoleDefinition, int> _roleRepository;
    /// <summary>
    /// 权限资源仓储。
    /// </summary>
    private readonly IRepository<PermissionResource, int> _permissionResourceRepository;

    /// <summary>
    /// 工作单元。
    /// </summary>
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// 模块权限注册表。
    /// </summary>
    private readonly IModulePermissionRegistry _modulePermissionRegistry;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<RolePermissionSeedInitializer> _logger;

    /// <summary>
    /// 种子状态存储。
    /// </summary>
    private readonly IRolePermissionSeedStatusStore _statusStore;

    /// <summary>
    /// 初始化角色权限初始化器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="modulePermissionRegistry">模块权限注册表。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="statusStore">种子状态存储。</param>
    public RolePermissionSeedInitializer(AppDbContext dbContext, IUnitOfWork unitOfWork, IModulePermissionRegistry modulePermissionRegistry, ILogger<RolePermissionSeedInitializer> logger, IRolePermissionSeedStatusStore statusStore)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _modulePermissionRegistry = modulePermissionRegistry ?? throw new ArgumentNullException(nameof(modulePermissionRegistry));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _statusStore = statusStore ?? throw new ArgumentNullException(nameof(statusStore));
        _rolePermissionRepository = _unitOfWork.GetRepository<RolePermissionBinding, int>();
        _roleRepository = _unitOfWork.GetRepository<RoleDefinition, int>();
        _permissionResourceRepository = _unitOfWork.GetRepository<PermissionResource, int>();
    }

    /// <summary>
    /// 执行角色权限初始化。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        IReadOnlyCollection<PermissionDefinition> permissionDefinitions = _modulePermissionRegistry
            .GetAll()
            .GroupBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToArray();
        IReadOnlyCollection<string> allPermissions = permissionDefinitions
            .Select(item => item.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (allPermissions.Count == 0)
        {
            stopwatch.Stop();
            _statusStore.Report("skipped", 0, "no_permissions", stopwatch.ElapsedMilliseconds);
            return;
        }

        Dictionary<string, HashSet<string>> targetBindings = BuildTargetBindings(allPermissions);
        IReadOnlyDictionary<string, (string Description, RoleDataScope DataScope)> roleDefinitions = BuildRoleDefinitions();
        int addedCount = 0;
        int roleAddedCount = 0;
        int roleUpdatedCount = 0;
        int bindingUpdatedCount = 0;
        int permissionResourceChangedCount = 0;
        DateTime utcNow = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow;
        HashSet<string> roleNames = targetBindings.Keys
            .Concat(roleDefinitions.Keys)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, RoleDefinition> existingRoles = await _dbContext.RoleDefinitions
            .Where(item => roleNames.Contains(item.RoleName))
            .ToDictionaryAsync(item => item.RoleName, StringComparer.OrdinalIgnoreCase, cancellationToken);
        foreach (string roleName in roleNames.OrderBy(item => item, StringComparer.OrdinalIgnoreCase))
        {
            (string Description, RoleDataScope DataScope) roleProfile = roleDefinitions.TryGetValue(roleName, out var profile)
                ? profile
                : ("基础角色", RoleDataScope.Self);
            if (!existingRoles.TryGetValue(roleName, out RoleDefinition? role))
            {
                await _roleRepository.AddAsync(new RoleDefinition
                {
                    RoleName = roleName,
                    Description = roleProfile.Description,
                    DataScope = roleProfile.DataScope,
                    Status = RoleStatus.Active,
                    CreatedAt = utcNow,
                    CreatedBy = "seed"
                }, cancellationToken);
                roleAddedCount++;
                continue;
            }

            bool roleChanged = false;
            if (!string.Equals(role.Description, roleProfile.Description, StringComparison.Ordinal))
            {
                role.Description = roleProfile.Description;
                roleChanged = true;
            }

            if (role.DataScope != roleProfile.DataScope)
            {
                role.DataScope = roleProfile.DataScope;
                roleChanged = true;
            }

            if (role.Status != RoleStatus.Active)
            {
                role.Status = RoleStatus.Active;
                roleChanged = true;
            }

            if (role.IsDeleted)
            {
                role.IsDeleted = false;
                role.DeletedAt = null;
                roleChanged = true;
            }

            if (roleChanged)
            {
                role.UpdatedAt = utcNow;
                role.UpdatedBy = "seed";
                roleUpdatedCount++;
            }
        }

        permissionResourceChangedCount = await SeedPermissionResourcesAsync(
            permissionDefinitions,
            utcNow,
            cancellationToken);
        if (permissionResourceChangedCount > 0 || roleAddedCount > 0 || roleUpdatedCount > 0)
        {
            await _unitOfWork.CommitAsync(cancellationToken);
        }
        Dictionary<string, int> permissionResourceIdByPermission = await _dbContext.PermissionResources
            .AsNoTracking()
            .Where(item => !item.IsDeleted && !string.IsNullOrWhiteSpace(item.PermissionName))
            .ToDictionaryAsync(
                item => item.PermissionName!,
                item => item.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);
        List<RolePermissionBinding> existingBindings = await _dbContext.RolePermissionBindings
            .Where(item => roleNames.Contains(item.RoleName))
            .ToListAsync(cancellationToken);
        HashSet<string> existingBindingKeys = existingBindings
            .Select(item => $"{item.RoleName}|{item.PermissionName}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (RolePermissionBinding binding in existingBindings)
        {
            if (!binding.ResourceId.HasValue
                && permissionResourceIdByPermission.TryGetValue(binding.PermissionName, out int resourceId))
            {
                binding.ResourceId = resourceId;
                binding.UpdatedAt = utcNow;
                binding.UpdatedBy = "seed";
                bindingUpdatedCount++;
            }
        }

        foreach ((string roleName, HashSet<string> permissions) in targetBindings)
        {
            foreach (string permission in permissions)
            {
                string bindingKey = $"{roleName}|{permission}";
                if (existingBindingKeys.Contains(bindingKey))
                {
                    continue;
                }

                permissionResourceIdByPermission.TryGetValue(permission, out int resourceId);
                await _rolePermissionRepository.AddAsync(new RolePermissionBinding
                {
                    RoleName = roleName,
                    PermissionName = permission,
                    ResourceId = resourceId == 0 ? null : resourceId,
                    CreatedAt = utcNow,
                    CreatedBy = "seed"
                }, cancellationToken);
                existingBindingKeys.Add(bindingKey);
                addedCount++;
            }
        }

        if (addedCount > 0
            || roleAddedCount > 0
            || roleUpdatedCount > 0
            || bindingUpdatedCount > 0
            || permissionResourceChangedCount > 0)
        {
            await _unitOfWork.CommitAsync(cancellationToken);
            stopwatch.Stop();
            _logger.LogInformation(
                "角色权限初始化完成，新增绑定 {AddedCount} 条，更新绑定 {BindingUpdatedCount} 条，新增角色 {RoleAddedCount} 个，更新角色 {RoleUpdatedCount} 个，权限资源变更 {PermissionResourceChangedCount} 条，耗时 {DurationMs}ms。",
                addedCount,
                bindingUpdatedCount,
                roleAddedCount,
                roleUpdatedCount,
                permissionResourceChangedCount,
                stopwatch.ElapsedMilliseconds);
            _statusStore.Report("seeded", addedCount, "ok", stopwatch.ElapsedMilliseconds);
            return;
        }

        stopwatch.Stop();
        _statusStore.Report("seeded", 0, "no_changes", stopwatch.ElapsedMilliseconds);
    }

    private static Dictionary<string, HashSet<string>> BuildTargetBindings(IReadOnlyCollection<string> allPermissions)
    {
        HashSet<string> allPermissionSet = allPermissions.ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> readOnlyPermissions = allPermissions
            .Where(permission => permission.EndsWith(".read", StringComparison.OrdinalIgnoreCase))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> identityAdminPermissions = allPermissions
            .Where(permission =>
                permission.StartsWith("users.", StringComparison.OrdinalIgnoreCase)
                || permission.StartsWith("roles.", StringComparison.OrdinalIgnoreCase)
                || permission.StartsWith("permissions.", StringComparison.OrdinalIgnoreCase)
                || permission.StartsWith("departments.", StringComparison.OrdinalIgnoreCase)
                || string.Equals(permission, "audits.read", StringComparison.OrdinalIgnoreCase))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> basicUserPermissions = allPermissions
            .Where(permission => string.Equals(permission, "users.read", StringComparison.OrdinalIgnoreCase))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, HashSet<string>> mappings = new(StringComparer.OrdinalIgnoreCase)
        {
            ["admin"] = allPermissionSet,
            ["identity_admin"] = identityAdminPermissions,
            ["operator"] = readOnlyPermissions,
            ["auditor"] = readOnlyPermissions,
            ["user"] = basicUserPermissions
        };
        return mappings;
    }

    private static IReadOnlyDictionary<string, (string Description, RoleDataScope DataScope)> BuildRoleDefinitions()
    {
        Dictionary<string, (string Description, RoleDataScope DataScope)> definitions = new(StringComparer.OrdinalIgnoreCase)
        {
            ["admin"] = ("平台超级管理员，具备全部权限。", RoleDataScope.All),
            ["identity_admin"] = ("身份与权限管理员，负责用户角色权限配置。", RoleDataScope.All),
            ["operator"] = ("运维操作员，默认只读访问各管理模块。", RoleDataScope.Department),
            ["auditor"] = ("审计员，负责审计与合规只读查询。", RoleDataScope.All),
            ["user"] = ("普通用户基础角色。", RoleDataScope.Self)
        };
        return definitions;
    }

    private async Task<int> SeedPermissionResourcesAsync(IReadOnlyCollection<PermissionDefinition> definitions, DateTime utcNow, CancellationToken cancellationToken)
    {
        int changedCount = 0;
        Dictionary<string, PermissionResource> existingByKey = (await _dbContext.PermissionResources
            .Where(item => !item.IsDeleted)
            .ToListAsync(cancellationToken))
            .ToDictionary(item => item.ResourceKey, StringComparer.OrdinalIgnoreCase);
        List<IGrouping<string, PermissionDefinition>> moduleGroups = definitions
            .GroupBy(item => item.Module ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();
        Dictionary<string, PermissionResource> moduleResources = new(StringComparer.OrdinalIgnoreCase);
        foreach (IGrouping<string, PermissionDefinition> moduleGroup in moduleGroups)
        {
            string moduleName = moduleGroup.Key;
            string moduleKey = $"module:{moduleName}";
            (PermissionResource moduleResource, bool moduleChanged) = await GetOrCreateResourceAsync(
                existingByKey,
                moduleKey,
                moduleName,
                moduleName,
                (int)PermissionResourceType.Menu,
                moduleName,
                null,
                null,
                utcNow,
                cancellationToken);
            if (moduleChanged)
            {
                changedCount++;
            }
            moduleResources[moduleName] = moduleResource;
        }

        if (moduleResources.Values.Any(item => item.Id == 0))
        {
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        foreach (IGrouping<string, PermissionDefinition> moduleGroup in moduleGroups)
        {
            string moduleName = moduleGroup.Key;
            foreach (PermissionDefinition definition in moduleGroup
                         .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
            {
                string permissionKey = $"permission:{definition.Name}";
                int? parentId = moduleResources.TryGetValue(moduleName, out PermissionResource? parentResource)
                    && parentResource.Id > 0
                    ? parentResource.Id
                    : null;
                var (_, permissionChanged) = await GetOrCreateResourceAsync(
                    existingByKey,
                    permissionKey,
                    definition.Name,
                    definition.Description,
                    (int)PermissionResourceType.Api,
                    moduleName,
                    definition.Name,
                    parentId,
                    utcNow,
                    cancellationToken);
                if (permissionChanged)
                {
                    changedCount++;
                }
            }
        }

        return changedCount;
    }

    private async Task<(PermissionResource Resource, bool Changed)> GetOrCreateResourceAsync(Dictionary<string, PermissionResource> existingByKey, string resourceKey, string name, string displayName, int resourceType, string module, string? permissionName, int? parentId, DateTime utcNow, CancellationToken cancellationToken)
    {
        if (existingByKey.TryGetValue(resourceKey, out PermissionResource? existing))
        {
            bool changed = false;
            if (!string.Equals(existing.Name, name, StringComparison.Ordinal)
                || !string.Equals(existing.DisplayName, displayName, StringComparison.Ordinal)
                || existing.ResourceType != resourceType
                || !string.Equals(existing.Module, module, StringComparison.Ordinal)
                || !string.Equals(existing.PermissionName, permissionName, StringComparison.Ordinal)
                || existing.ParentId != parentId)
            {
                existing.Name = name;
                existing.DisplayName = displayName;
                existing.ResourceType = resourceType;
                existing.Module = module;
                existing.PermissionName = permissionName;
                existing.ParentId = parentId;
                existing.UpdatedAt = utcNow;
                existing.UpdatedBy = "seed";
                changed = true;
            }

            return (existing, changed);
        }

        PermissionResource created = new()
        {
            ResourceKey = resourceKey,
            Name = name,
            DisplayName = displayName,
            ResourceType = resourceType,
            Module = module,
            PermissionName = permissionName,
            ParentId = parentId,
            CreatedAt = utcNow,
            CreatedBy = "seed"
        };
        await _permissionResourceRepository.AddAsync(created, cancellationToken);
        existingByKey[resourceKey] = created;
        return (created, true);
    }
}



