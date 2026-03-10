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
    /// 初始化批量授予角色权限命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="modulePermissionRegistry">模块权限注册表。</param>
    public BatchGrantRolePermissionsCommandHandler(
        AppDbContext dbContext,
        IUnitOfWork unitOfWork,
        IModulePermissionRegistry modulePermissionRegistry)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        var resolvedUnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _bindingRepository = resolvedUnitOfWork.GetRepository<RolePermissionBinding, int>();
        _modulePermissionRegistry = modulePermissionRegistry ??
            throw new ArgumentNullException(nameof(modulePermissionRegistry));
    }

    /// <summary>
    /// 批量授予角色权限并返回最新权限摘要。
    /// </summary>
    /// <param name="command">批量授予角色权限命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色权限摘要结果。</returns>
    public async Task<IResult<RolePermissionSummary>> HandleAsync(
        BatchGrantRolePermissionsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.RoleName))
        {
            return Result<RolePermissionSummary>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
        }

        string normalizedRoleName = command.RoleName.Trim();
        string[] normalizedPermissions = NormalizePermissions(command.PermissionNames);
        if (normalizedPermissions.Length > 0)
        {
            HashSet<string> knownPermissions = _modulePermissionRegistry
                .GetAll()
                .Select(definition => definition.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            string? unknown = normalizedPermissions.FirstOrDefault(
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
        HashSet<string> targetPermissions = normalizedPermissions
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (RolePermissionBinding binding in existingBindings.Where(
                     item => !targetPermissions.Contains(item.PermissionName)))
        {
            await _bindingRepository.DeleteAsync(binding, cancellationToken);
        }

        foreach (string permission in normalizedPermissions.Where(item => !existingPermissions.Contains(item)))
        {
            await _bindingRepository.AddAsync(new RolePermissionBinding
            {
                RoleName = normalizedRoleName,
                PermissionName = permission,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "system"
            }, cancellationToken);
        }

        IReadOnlyCollection<string> permissions = normalizedPermissions
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return Result<RolePermissionSummary>.Success(
            new RolePermissionSummary(normalizedRoleName, permissions, DateTime.UtcNow));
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
}
