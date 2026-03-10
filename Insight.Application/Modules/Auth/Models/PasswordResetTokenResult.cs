namespace Insight.Application.Modules.Auth.Models;

/// <summary>
/// 密码重置令牌返回结果。
/// </summary>
/// <param name="UserId">用户账号标识。</param>
/// <param name="Token">重置令牌。</param>
/// <param name="ExpiresAtUtc">过期时间（UTC）。</param>
public sealed record PasswordResetTokenResult(string UserId, string Token, DateTime ExpiresAtUtc);
