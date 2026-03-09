using Insight.Application.Commands;
using Insight.Application.Interfaces;

namespace Insight.Application.Modules.PermissionManagement.Commands;

public sealed class RevokeRolePermissionCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public string RoleName { get; init; } = string.Empty;

    public string PermissionName { get; init; } = string.Empty;

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "permissions.revoke" };
}
