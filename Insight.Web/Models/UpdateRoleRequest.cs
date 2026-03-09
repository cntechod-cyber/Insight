namespace Insight.Web.Models;

public sealed class UpdateRoleRequest
{
    public string? NewRoleName { get; init; }

    public string? Description { get; init; }
}
