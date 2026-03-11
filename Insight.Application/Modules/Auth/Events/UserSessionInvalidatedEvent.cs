namespace Insight.Application.Modules.Auth.Events;

public sealed record UserSessionInvalidatedEvent(string UserId, string SessionVersion, string Reason, DateTime OccurredAtUtc);
