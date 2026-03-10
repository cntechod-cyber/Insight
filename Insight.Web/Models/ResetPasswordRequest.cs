namespace Insight.Web.Models;

/// <summary>
/// 类型定义。
/// </summary>
public sealed class ResetPasswordRequest
{
    /// <summary>
    /// 属性定义。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string Token { get; init; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string NewPassword { get; init; } = string.Empty;
}
