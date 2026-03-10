namespace Insight.Web.Models;

/// <summary>
/// 类型定义。
/// </summary>
public sealed class UpdatePasswordRequest
{
    /// <summary>
    /// 属性定义。
    /// </summary>
    public string CurrentPassword { get; init; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string NewPassword { get; init; } = string.Empty;
}
