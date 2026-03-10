namespace Insight.Application.Modules.Auth.Models;

public sealed record PasswordResetTokenResult(string UserId, string Token, DateTime ExpiresAtUtc);
