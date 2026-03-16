namespace Insight.Web.Modules.Auth.Requests;

/// <summary>
/// 单点登录请求。
/// </summary>
public sealed class SsoLoginRequest
{
    /// <summary>
    /// 单点登录令牌。
    /// </summary>
    public string Token { get; init; } = string.Empty;
}


