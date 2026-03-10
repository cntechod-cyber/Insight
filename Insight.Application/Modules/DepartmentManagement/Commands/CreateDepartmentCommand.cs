using Insight.Application.Commands;
using Insight.Application.Interfaces;

namespace Insight.Application.Modules.DepartmentManagement.Commands;

public sealed class CreateDepartmentCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public string DepartmentCode { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public int? ParentId { get; init; }

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "departments.write" };
}
