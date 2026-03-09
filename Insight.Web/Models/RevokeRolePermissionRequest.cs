namespace Insight.Web.Models;

public sealed class RevokeRolePermissionRequest
{
    public string RoleName { get; init; } = string.Empty;

    public string PermissionName { get; init; } = string.Empty;
}
