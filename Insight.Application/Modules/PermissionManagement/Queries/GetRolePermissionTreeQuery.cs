using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Messaging.Queries;

namespace Insight.Application.Modules.PermissionManagement.Queries;

public sealed class GetRolePermissionTreeQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public string RoleName { get; init; } = string.Empty;

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "permissions.read" };
}


