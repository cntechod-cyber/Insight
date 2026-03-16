namespace Insight.Web.Modules.Auth.Requests;

/// <summary>
/// 重置密码请求。
/// </summary>
public sealed class ResetPasswordRequest
{
    /// <summary>
    /// 用户账号。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 重置令牌。
    /// </summary>
    public string Token { get; init; } = string.Empty;

    /// <summary>
    /// 新密码。
    /// </summary>
    public string NewPassword { get; init; } = string.Empty;
}


