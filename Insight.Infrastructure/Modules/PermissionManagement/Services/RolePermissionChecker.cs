using Insight.Application.Core.Interfaces;
using Insight.Infrastructure.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.PermissionManagement.Services;

/// <summary>
/// 角色权限校验器实现。
/// </summary>
public sealed class RolePermissionChecker : IRolePermissionChecker
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化角色权限校验器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public RolePermissionChecker(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 校验角色集合是否拥有任一所需权限。
    /// </summary>
    /// <param name="roles">当前用户角色集合。</param>
    /// <param name="requiredPermissions">所需权限集合。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>拥有任一权限返回 true，否则返回 false。</returns>
    public async Task<bool> HasAnyPermissionAsync(IReadOnlyCollection<string> roles, IReadOnlyCollection<string> requiredPermissions, CancellationToken cancellationToken = default)
    {
        if (roles == null || roles.Count == 0 || requiredPermissions == null || requiredPermissions.Count == 0)
        {
            return false;
        }

        string[] normalizedRoles = roles
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        string[] normalizedPermissions = requiredPermissions
            .Where(permission => !string.IsNullOrWhiteSpace(permission))
            .Select(permission => permission.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (normalizedRoles.Length == 0 || normalizedPermissions.Length == 0)
        {
            return false;
        }

        bool directMatched = await _dbContext.RolePermissionBindings
            .AsNoTracking()
            .AnyAsync(
                item => normalizedRoles.Contains(item.RoleName) && normalizedPermissions.Contains(item.PermissionName),
                cancellationToken);
        if (directMatched)
        {
            return true;
        }

        return await _dbContext.RolePermissionBindings
            .AsNoTracking()
            .Where(item => normalizedRoles.Contains(item.RoleName) && item.ResourceId.HasValue)
            .Join(
                _dbContext.PermissionResources.AsNoTracking(),
                binding => binding.ResourceId,
                resource => (int?)resource.Id,
                (binding, resource) => resource.PermissionName)
            .AnyAsync(
                permissionName =>
                    !string.IsNullOrWhiteSpace(permissionName)
                    && normalizedPermissions.Contains(permissionName),
                cancellationToken);
    }
}



