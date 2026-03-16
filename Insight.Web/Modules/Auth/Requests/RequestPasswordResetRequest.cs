namespace Insight.Web.Modules.Auth.Requests;

/// <summary>
/// 请求重置密码。
/// </summary>
public sealed class RequestPasswordResetRequest
{
    /// <summary>
    /// 用户账号。
    /// </summary>
    public string UserId { get; init; } = string.Empty;
}


