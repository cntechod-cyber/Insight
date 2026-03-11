using Insight.Application.Interfaces;
using Insight.Application.Queries;

namespace Insight.Application.Modules.PermissionManagement.Queries;

public sealed class GetRolePermissionTreeQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public string RoleName { get; init; } = string.Empty;

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "permissions.read" };
}
