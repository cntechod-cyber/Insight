namespace Insight.Web.Models;

public sealed class CreateRoleRequest
{
    public string RoleName { get; init; } = string.Empty;

    public string? Description { get; init; }
}
