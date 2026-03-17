namespace Insight.Application.Modules.Auth.Models;

/// <summary>
/// 登录验证码返回结果。
/// </summary>
/// <param name="UserId">用户账号标识。</param>
/// <param name="Token">验证码令牌。</param>
/// <param name="Code">验证码内容。</param>
/// <param name="ExpiresAtUtc">过期时间（UTC）。</param>
public sealed record LoginChallengeResult(string UserId, string Token, string Code, DateTime ExpiresAtUtc);
