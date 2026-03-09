using Insight.Application.Commands;
using Insight.Application.Interfaces;

namespace Insight.Application.Modules.UserManagement.Commands;

public sealed class DisableUserCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public string UserId { get; init; } = string.Empty;

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "users.disable" };
}
