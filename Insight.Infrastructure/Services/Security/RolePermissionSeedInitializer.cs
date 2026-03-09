using Insight.Application.Interfaces;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Services.Security;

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
    private readonly IRepository<RoleDefinition, int> _roleRepository;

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
    }

    /// <summary>
    /// 执行角色权限初始化。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        IReadOnlyCollection<string> allPermissions = _modulePermissionRegistry
            .GetAll()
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
        HashSet<string> existingBindings = await _dbContext.RolePermissionBindings
            .AsNoTracking()
            .Select(item => $"{item.RoleName}|{item.PermissionName}")
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        int addedCount = 0;
        int roleAddedCount = 0;
        DateTime utcNow = DateTime.UtcNow;
        HashSet<string> roleNames = targetBindings.Keys
            .Concat(new[] { "user" })
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (string roleName in roleNames)
        {
            bool roleExists = await _dbContext.RoleDefinitions.AnyAsync(
                item => item.RoleName == roleName && !item.IsDeleted,
                cancellationToken);
            if (roleExists)
            {
                continue;
            }

            await _roleRepository.AddAsync(new RoleDefinition
            {
                RoleName = roleName,
                Status = Insight.Models.Enums.RoleStatus.Active,
                CreatedAt = utcNow,
                CreatedBy = "seed"
            }, cancellationToken);
            roleAddedCount++;
        }

        foreach ((string roleName, HashSet<string> permissions) in targetBindings)
        {
            foreach (string permission in permissions)
            {
                string bindingKey = $"{roleName}|{permission}";
                if (existingBindings.Contains(bindingKey))
                {
                    continue;
                }

                await _rolePermissionRepository.AddAsync(new RolePermissionBinding
                {
                    RoleName = roleName,
                    PermissionName = permission,
                    CreatedAt = utcNow,
                    CreatedBy = "seed"
                }, cancellationToken);
                existingBindings.Add(bindingKey);
                addedCount++;
            }
        }

        if (addedCount > 0 || roleAddedCount > 0)
        {
            await _unitOfWork.CommitAsync(cancellationToken);
            stopwatch.Stop();
            _logger.LogInformation("角色权限初始化完成，新增绑定 {AddedCount} 条，耗时 {DurationMs}ms。", addedCount, stopwatch.ElapsedMilliseconds);
            _statusStore.Report("seeded", addedCount, "ok", stopwatch.ElapsedMilliseconds);
            return;
        }

        stopwatch.Stop();
        _statusStore.Report("seeded", 0, "no_changes", stopwatch.ElapsedMilliseconds);
    }

    private static Dictionary<string, HashSet<string>> BuildTargetBindings(IReadOnlyCollection<string> allPermissions)
    {
        Dictionary<string, HashSet<string>> mappings = new(StringComparer.OrdinalIgnoreCase)
        {
            ["admin"] = allPermissions.ToHashSet(StringComparer.OrdinalIgnoreCase),
            ["operator"] = allPermissions
                .Where(permission => permission.EndsWith(".read", StringComparison.OrdinalIgnoreCase))
                .ToHashSet(StringComparer.OrdinalIgnoreCase)
        };
        return mappings;
    }
}
