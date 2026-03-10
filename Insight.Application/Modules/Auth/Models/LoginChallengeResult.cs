namespace Insight.Application.Modules.Auth.Models;

public sealed record LoginChallengeResult(string UserId, string Token, string Code, DateTime ExpiresAtUtc);
