using Insight.Application.Modules.Auth.Events;
using Insight.Shared.Events.Interfaces;
using Insight.Web.Services.Notifications.Interfaces;

namespace Insight.Web.Services.Notifications;

/// <summary>
/// 用户会话失效事件处理器，用于转发通知。
/// </summary>
public sealed class UserSessionInvalidatedEventHandler : IEventHandler<UserSessionInvalidatedEvent>
{
    /// <summary>
    /// 用户会话通知中心。
    /// </summary>
    private readonly IUserSessionNotificationHub _notificationHub;

    /// <summary>
    /// 初始化会话失效事件处理器。
    /// </summary>
    /// <param name="notificationHub">会话通知中心。</param>
    public UserSessionInvalidatedEventHandler(IUserSessionNotificationHub notificationHub)
    {
        _notificationHub = notificationHub ?? throw new ArgumentNullException(nameof(notificationHub));
    }

    /// <summary>
    /// 处理会话失效事件。
    /// </summary>
    /// <param name="event">会话失效事件。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public Task HandleAsync(UserSessionInvalidatedEvent @event, CancellationToken cancellationToken = default)
    {
        return _notificationHub.PublishAsync(@event, cancellationToken);
    }
}
