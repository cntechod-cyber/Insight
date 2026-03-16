namespace Insight.Web.Modules.Auth.Requests;

/// <summary>
/// 注销请求。
/// </summary>
public sealed class LogoutRequest
{
    /// <summary>
    /// 会话令牌。
    /// </summary>
    public string Token { get; init; } = string.Empty;
}


