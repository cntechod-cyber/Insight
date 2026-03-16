namespace Insight.Web.Modules.Auth.Requests;

/// <summary>
/// 更新密码请求。
/// </summary>
public sealed class UpdatePasswordRequest
{
    /// <summary>
    /// 当前密码。
    /// </summary>
    public string CurrentPassword { get; init; } = string.Empty;

    /// <summary>
    /// 新密码。
    /// </summary>
    public string NewPassword { get; init; } = string.Empty;
}


