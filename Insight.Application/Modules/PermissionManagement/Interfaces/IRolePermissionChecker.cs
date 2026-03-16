namespace Insight.Application.Modules.PermissionManagement.Interfaces;

/// <summary>
/// 角色权限校验器接口。
/// </summary>
public interface IRolePermissionChecker
{
    /// <summary>
    /// 校验角色集合是否拥有任一所需权限。
    /// </summary>
    /// <param name="roles">当前用户角色集合。</param>
    /// <param name="requiredPermissions">所需权限集合。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>拥有任一权限返回 true，否则返回 false。</returns>
    Task<bool> HasAnyPermissionAsync(IReadOnlyCollection<string> roles, IReadOnlyCollection<string> requiredPermissions, CancellationToken cancellationToken = default);
}


