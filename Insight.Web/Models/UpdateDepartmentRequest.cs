namespace Insight.Web.Models;

public sealed class UpdateDepartmentRequest
{
    public string? DepartmentCode { get; init; }

    public string? Name { get; init; }

    public int? ParentId { get; init; }
}
