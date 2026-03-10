using Insight.Application.Interfaces;
using Insight.Application.Queries;

namespace Insight.Application.Modules.DepartmentManagement.Queries;

public sealed class GetDepartmentListQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public bool IncludeInactive { get; init; }

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "departments.read" };
}
