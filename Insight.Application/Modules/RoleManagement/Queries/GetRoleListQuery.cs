using Insight.Application.Interfaces;
using Insight.Application.Queries;

namespace Insight.Application.Modules.RoleManagement.Queries;

public sealed class GetRoleListQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public bool ActiveOnly { get; init; }

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "roles.read" };
}
