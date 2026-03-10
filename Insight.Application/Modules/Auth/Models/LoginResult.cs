namespace Insight.Application.Modules.Auth.Models;

/// <summary>
/// 登录成功返回结果。
/// </summary>
/// <param name="UserId">用户账号标识。</param>
/// <param name="Token">访问令牌。</param>
/// <param name="ExpiresAtUtc">过期时间（UTC）。</param>
/// <param name="Roles">用户角色集合。</param>
/// <param name="SessionVersion">会话版本号。</param>
public sealed record LoginResult(
    string UserId,
    string Token,
    DateTime ExpiresAtUtc,
    IReadOnlyCollection<string> Roles,
    string SessionVersion);
