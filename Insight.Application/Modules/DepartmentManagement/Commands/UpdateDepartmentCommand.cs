using Insight.Application.Commands;
using Insight.Application.Interfaces;

namespace Insight.Application.Modules.DepartmentManagement.Commands;

public sealed class UpdateDepartmentCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public int Id { get; init; }

    public string? DepartmentCode { get; init; }

    public string? Name { get; init; }

    public int? ParentId { get; init; }

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "departments.write" };
}
