using Insight.Application.Modules.Auth.Events;
using Insight.Web.Services.Notifications.Interfaces;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Insight.Web.Services.Notifications;

public sealed class UserSessionNotificationHub : IUserSessionNotificationHub
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, Channel<UserSessionInvalidatedEvent>>> _channels = new(StringComparer.OrdinalIgnoreCase);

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
