namespace Insight.Models.Entities;

/// <summary>
/// 部门实体。
/// </summary>
public class Department : BaseEntity
{
    /// <summary>
    /// 部门编码。
    /// </summary>
    public string DepartmentCode { get; set; } = string.Empty;

    /// <summary>
    /// 部门名称。
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 上级部门标识。
    /// </summary>
    public int? ParentId { get; set; }

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool IsActive { get; set; } = true;
}
