using Insight.Application.Modules.Auth.Events;
using Insight.Web.Services.Notifications.Interfaces;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Insight.Web.Services.Notifications;

/// <summary>
/// 用户会话通知中心，负责会话失效事件的发布与订阅。
/// </summary>
public sealed class UserSessionNotificationHub : IUserSessionNotificationHub
{
    /// <summary>
    /// 会话订阅通道集合，按用户标识分组。
    /// </summary>
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, Channel<UserSessionInvalidatedEvent>>> _channels = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 发布用户会话失效通知。
    /// </summary>
    /// <param name="notification">会话失效事件。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task PublishAsync(UserSessionInvalidatedEvent notification, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(notification.UserId))
        {
            return;
        }

        string normalizedUserId = notification.UserId.Trim();
        if (!_channels.TryGetValue(normalizedUserId, out ConcurrentDictionary<Guid, Channel<UserSessionInvalidatedEvent>>? channels))
        {
            return;
        }

        foreach (Channel<UserSessionInvalidatedEvent> channel in channels.Values)
        {
            if (!channel.Writer.TryWrite(notification))
            {
                await channel.Writer.WriteAsync(notification, cancellationToken);
            }
        }
    }

    /// <summary>
    /// 订阅指定用户的会话失效事件流。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>会话失效事件异步流。</returns>
    public async IAsyncEnumerable<UserSessionInvalidatedEvent> SubscribeAsync(string userId, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            yield break;
        }

        string normalizedUserId = userId.Trim();
        var channel = Channel.CreateUnbounded<UserSessionInvalidatedEvent>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });
        ConcurrentDictionary<Guid, Channel<UserSessionInvalidatedEvent>> userChannels = _channels.GetOrAdd(
            normalizedUserId,
            _ => new ConcurrentDictionary<Guid, Channel<UserSessionInvalidatedEvent>>());
        Guid subscriptionId = Guid.NewGuid();
        userChannels[subscriptionId] = channel;

        try
        {
            await foreach (UserSessionInvalidatedEvent notification in channel.Reader.ReadAllAsync(cancellationToken))
            {
                yield return notification;
            }
        }
        finally
        {
            channel.Writer.TryComplete();
            if (userChannels.TryRemove(subscriptionId, out _))
            {
                if (userChannels.IsEmpty)
                {
                    _channels.TryRemove(normalizedUserId, out _);
                }
            }
        }
    }
}
