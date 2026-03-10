namespace Insight.Web.Models;

/// <summary>
/// 类型定义。
/// </summary>
public sealed class ImportUserItemRequest
{
    /// <summary>
    /// 属性定义。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string Email { get; init; } = string.Empty;

    /// <summary>
    /// 方法定义。
    /// </summary>
    public IReadOnlyCollection<string> Roles { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? PhoneNumber { get; init; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? AvatarUrl { get; init; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public int? DepartmentId { get; init; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? Password { get; init; }
}
