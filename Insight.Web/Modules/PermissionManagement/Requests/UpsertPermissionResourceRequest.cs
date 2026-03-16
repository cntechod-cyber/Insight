using Insight.Application.Modules.PermissionManagement.Enums;

namespace Insight.Web.Modules.PermissionManagement.Requests;

/// <summary>
/// 新增或更新权限资源请求。
/// </summary>
public sealed class UpsertPermissionResourceRequest
{
    /// <summary>
    /// 资源唯一标识。
    /// </summary>
    public string ResourceKey { get; init; } = string.Empty;

    /// <summary>
    /// 资源名称。
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 资源显示名称。
    /// </summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// 资源类型。
    /// </summary>
    public PermissionResourceType ResourceType { get; init; }

    /// <summary>
    /// 所属模块。
    /// </summary>
    public string Module { get; init; } = string.Empty;

    /// <summary>
    /// 关联的权限名称。
    /// </summary>
    public string? PermissionName { get; init; }

    /// <summary>
    /// 上级资源标识。
    /// </summary>
    public string? ParentResourceKey { get; init; }
}


