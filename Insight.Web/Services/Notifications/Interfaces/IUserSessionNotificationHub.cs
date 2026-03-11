using Insight.Application.Modules.Auth.Events;

namespace Insight.Web.Services.Notifications.Interfaces;

/// <summary>
/// 用户会话通知集线器，提供用户会话失效事件的发布和订阅功能。
/// </summary>
public interface IUserSessionNotificationHub
{
    /// <summary>
    /// 异步发布用户会话失效事件到所有已订阅的客户端。
    /// </summary>
    /// <param name="notification">用户会话失效事件。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    Task PublishAsync(UserSessionInvalidatedEvent notification, CancellationToken cancellationToken = default);

    /// <summary>
    /// 异步订阅指定用户的会话失效事件。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>异步枚举器，返回用户的会话失效事件流。</returns>
    IAsyncEnumerable<UserSessionInvalidatedEvent> SubscribeAsync(string userId, CancellationToken cancellationToken = default);
}
