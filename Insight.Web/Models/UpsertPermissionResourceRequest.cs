using Insight.Application.Modules.PermissionManagement.Enums;

namespace Insight.Web.Models;

/// <summary>
/// 类型定义。
/// </summary>
public sealed class UpsertPermissionResourceRequest
{
    /// <summary>
    /// 属性定义。
    /// </summary>
    public string ResourceKey { get; init; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public PermissionResourceType ResourceType { get; init; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string Module { get; init; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? PermissionName { get; init; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? ParentResourceKey { get; init; }
}
