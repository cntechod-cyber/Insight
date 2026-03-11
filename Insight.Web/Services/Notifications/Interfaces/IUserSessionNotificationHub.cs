using Insight.Application.Modules.Auth.Events;

namespace Insight.Web.Services.Notifications.Interfaces;

public interface IUserSessionNotificationHub
{
    Task PublishAsync(UserSessionInvalidatedEvent notification, CancellationToken cancellationToken = default);

    IAsyncEnumerable<UserSessionInvalidatedEvent> SubscribeAsync(string userId, CancellationToken cancellationToken = default);
}
