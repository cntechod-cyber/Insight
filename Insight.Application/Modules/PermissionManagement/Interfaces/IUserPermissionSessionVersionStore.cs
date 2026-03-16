namespace Insight.Application.Modules.PermissionManagement.Interfaces;

/// <summary>
/// 用户权限会话版本存储接口。
/// </summary>
public interface IUserPermissionSessionVersionStore
{
    /// <summary>
    /// 获取或初始化用户权限会话版本。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>会话版本。</returns>
    Task<string> GetOrCreateAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// 刷新用户权限会话版本。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>刷新后的会话版本。</returns>
    Task<string> RefreshAsync(string userId, string? reason = null, CancellationToken cancellationToken = default);
}


