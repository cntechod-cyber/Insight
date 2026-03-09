using Insight.Application.Commands;
using Insight.Application.Interfaces;

namespace Insight.Application.Modules.UserManagement.Commands;

public sealed class UpdateUserCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public string UserId { get; init; } = string.Empty;

    public string? DisplayName { get; init; }

    public string? Email { get; init; }

    public IReadOnlyCollection<string>? Roles { get; init; }

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "users.update" };
}
