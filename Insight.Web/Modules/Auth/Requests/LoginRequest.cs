namespace Insight.Web.Modules.Auth.Requests;

/// <summary>
/// 登录请求。
/// </summary>
public sealed class LoginRequest
{
    /// <summary>
    /// 用户账号。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 用户密码。
    /// </summary>
    public string Password { get; init; } = string.Empty;

    /// <summary>
    /// 验证码令牌。
    /// </summary>
    public string? CaptchaToken { get; init; }

    /// <summary>
    /// 验证码内容。
    /// </summary>
    public string? CaptchaCode { get; init; }
}


