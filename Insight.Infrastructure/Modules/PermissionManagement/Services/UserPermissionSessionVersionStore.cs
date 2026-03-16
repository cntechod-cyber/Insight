using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.Auth.Events;
using Insight.Shared.Cache.Interfaces;
using Insight.Shared.Events.Interfaces;

namespace Insight.Infrastructure.Modules.PermissionManagement.Services;

/// <summary>
/// 用户权限会话版本存储实现。
/// </summary>
public sealed class UserPermissionSessionVersionStore : IUserPermissionSessionVersionStore
{
    /// <summary>
    /// 缓存服务。
    /// </summary>
    private readonly ICacheService _cacheService;
    private readonly IEventPublisher _eventPublisher;

    /// <summary>
    /// 初始化用户权限会话版本存储实例。
    /// </summary>
    /// <param name="cacheService">缓存服务。</param>
    public UserPermissionSessionVersionStore(ICacheService cacheService, IEventPublisher eventPublisher)
    {
        _cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
        _eventPublisher = eventPublisher ?? throw new ArgumentNullException(nameof(eventPublisher));
    }

    /// <summary>
    /// 获取或初始化用户权限会话版本。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>会话版本。</returns>
    public async Task<string> GetOrCreateAsync(string userId, CancellationToken cancellationToken = default)
    {
        string key = BuildKey(userId);
        string? current = await _cacheService.GetAsync<string>(key, cancellationToken);
        if (!string.IsNullOrWhiteSpace(current))
        {
            return current;
        }

        string created = CreateVersion();
        await _cacheService.SetAsync(key, created, TimeSpan.FromDays(7), cancellationToken);
        return created;
    }

    /// <summary>
    /// 刷新用户权限会话版本。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>刷新后的会话版本。</returns>
    public async Task<string> RefreshAsync(string userId, string? reason = null, CancellationToken cancellationToken = default)
    {
        string key = BuildKey(userId);
        string refreshed = CreateVersion();
        await _cacheService.SetAsync(key, refreshed, TimeSpan.FromDays(7), cancellationToken);
        string normalizedReason = string.IsNullOrWhiteSpace(reason) ? "PermissionRefresh" : reason.Trim();
        await _eventPublisher.PublishAsync(
            new UserSessionInvalidatedEvent(userId, refreshed, normalizedReason, global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow),
            cancellationToken);
        return refreshed;
    }

    /// <summary>
    /// 构建缓存键。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <returns>缓存键。</returns>
    private static string BuildKey(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("用户标识不能为空。", nameof(userId));
        }

        return $"permission-session-version:{userId.Trim()}";
    }

    /// <summary>
    /// 创建会话版本。
    /// </summary>
    /// <returns>会话版本。</returns>
    private static string CreateVersion()
    {
        return Guid.NewGuid().ToString("N");
    }
}



