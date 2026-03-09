using Insight.Application.Commands;
using Insight.Application.Interfaces;

namespace Insight.Application.Modules.RoleManagement.Commands;

public sealed class CreateRoleCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public string RoleName { get; init; } = string.Empty;

    public string? Description { get; init; }

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "roles.create" };
}
