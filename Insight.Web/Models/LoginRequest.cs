namespace Insight.Web.Models;

/// <summary>
/// 类型定义。
/// </summary>
public sealed class LoginRequest
{
    /// <summary>
    /// 属性定义。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string Password { get; init; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? CaptchaToken { get; init; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? CaptchaCode { get; init; }
}
