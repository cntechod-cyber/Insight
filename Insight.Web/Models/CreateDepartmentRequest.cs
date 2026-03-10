namespace Insight.Web.Models;

public sealed class CreateDepartmentRequest
{
    public string DepartmentCode { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public int? ParentId { get; init; }
}
