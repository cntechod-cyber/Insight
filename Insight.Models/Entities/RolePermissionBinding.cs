namespace Insight.Models.Entities;

/// <summary>
/// 角色权限绑定实体。
/// </summary>
public sealed class RolePermissionBinding : BaseEntity
{
    /// <summary>
    /// 角色名称。
    /// </summary>
    public string RoleName { get; set; } = string.Empty;

    /// <summary>
    /// 权限名称。
    /// </summary>
    public string PermissionName { get; set; } = string.Empty;

    /// <summary>
    /// 资源标识。
    /// </summary>
    public int? ResourceId { get; set; }
}
