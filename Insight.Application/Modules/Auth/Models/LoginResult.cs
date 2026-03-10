namespace Insight.Application.Modules.Auth.Models;

public sealed record LoginResult(
    string UserId,
    string Token,
    DateTime ExpiresAtUtc,
    IReadOnlyCollection<string> Roles,
    string SessionVersion);
