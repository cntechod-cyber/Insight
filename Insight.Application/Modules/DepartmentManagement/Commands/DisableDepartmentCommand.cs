using Insight.Application.Commands;
using Insight.Application.Interfaces;

namespace Insight.Application.Modules.DepartmentManagement.Commands;

public sealed class DisableDepartmentCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public int Id { get; init; }

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "departments.write" };
}
