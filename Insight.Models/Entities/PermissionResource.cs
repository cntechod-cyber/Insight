namespace Insight.Models.Entities;

/// <summary>
/// 权限资源实体。
/// </summary>
public sealed class PermissionResource : BaseEntity
{
    /// <summary>
    /// 资源键。
    /// </summary>
    public string ResourceKey { get; set; } = string.Empty;

    /// <summary>
    /// 资源名称。
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 资源显示名称。
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// 资源类型。
    /// </summary>
    public int ResourceType { get; set; }

    /// <summary>
    /// 所属模块。
    /// </summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>
    /// 关联权限名称。
    /// </summary>
    public string? PermissionName { get; set; }

    /// <summary>
    /// 父资源标识。
    /// </summary>
    public int? ParentId { get; set; }
}
