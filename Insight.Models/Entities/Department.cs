namespace Insight.Models.Entities;

public class Department : BaseEntity
{
    public string DepartmentCode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int? ParentId { get; set; }

    public bool IsActive { get; set; } = true;
}
