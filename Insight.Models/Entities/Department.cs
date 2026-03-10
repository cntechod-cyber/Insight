namespace Insight.Models.Entities;

/// <summary>
/// 类型定义。
/// </summary>
public class Department : BaseEntity
{
    /// <summary>
    /// 属性定义。
    /// </summary>
    public string DepartmentCode { get; set; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 属性定义。
    /// </summary>
    public int? ParentId { get; set; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public bool IsActive { get; set; } = true;
}
