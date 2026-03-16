namespace Insight.Web.Modules.Auth.Requests;

/// <summary>
/// 登录挑战请求。
/// </summary>
public sealed class LoginChallengeRequest
{
    /// <summary>
    /// 用户账号。
    /// </summary>
    public string UserId { get; init; } = string.Empty;
}


