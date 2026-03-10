using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Modules.UserManagement.Models;

namespace Insight.Application.Modules.UserManagement.Commands;

public sealed class ImportUsersCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public IReadOnlyCollection<ImportUserItem> Users { get; init; } = Array.Empty<ImportUserItem>();

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "users.update" };
}
