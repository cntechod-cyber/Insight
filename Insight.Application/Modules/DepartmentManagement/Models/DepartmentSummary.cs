namespace Insight.Application.Modules.DepartmentManagement.Models;

public sealed record DepartmentSummary(
    int Id,
    string DepartmentCode,
    string Name,
    int? ParentId,
    bool IsActive,
    DateTime CreatedAt);
