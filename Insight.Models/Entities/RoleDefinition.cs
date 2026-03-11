using Insight.Models.Enums;

namespace Insight.Models.Entities;

/// <summary>
/// 角色定义实体，描述系统角色及其状态信息。
/// </summary>
public class RoleDefinition : BaseEntity
{
    /// <summary>
    /// 角色名称。
    /// </summary>
    public string RoleName { get; set; } = string.Empty;

    /// <summary>
    /// 角色描述。
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 角色状态。
    /// </summary>
    public RoleStatus Status { get; set; } = RoleStatus.Active;

    /// <summary>
    /// 角色数据范围。
    /// </summary>
    public RoleDataScope DataScope { get; set; } = RoleDataScope.Department;
}
