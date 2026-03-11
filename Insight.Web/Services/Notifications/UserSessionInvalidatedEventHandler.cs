using Insight.Application.Modules.Auth.Events;
using Insight.Shared.Events.Interfaces;
using Insight.Web.Services.Notifications.Interfaces;

namespace Insight.Web.Services.Notifications;

public sealed class UserSessionInvalidatedEventHandler : IEventHandler<UserSessionInvalidatedEvent>
{
    private readonly IUserSessionNotificationHub _notificationHub;

    public UserSessionInvalidatedEventHandler(IUserSessionNotificationHub notificationHub)
    {
        _notificationHub = notificationHub ?? throw new ArgumentNullException(nameof(notificationHub));
    }

    public Task HandleAsync(UserSessionInvalidatedEvent @event, CancellationToken cancellationToken = default)
    {
        return _notificationHub.PublishAsync(@event, cancellationToken);
    }
}
