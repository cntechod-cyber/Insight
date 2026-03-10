using Insight.Application.Commands;
using Insight.Application.Interfaces;

namespace Insight.Application.Modules.UserManagement.Commands;

public sealed class BatchDisableUsersCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public IReadOnlyCollection<string> UserIds { get; init; } = Array.Empty<string>();

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "users.update" };
}
