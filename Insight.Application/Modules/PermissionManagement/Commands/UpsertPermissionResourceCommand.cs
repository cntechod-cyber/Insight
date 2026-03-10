using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Modules.PermissionManagement.Enums;

namespace Insight.Application.Modules.PermissionManagement.Commands;

public sealed class UpsertPermissionResourceCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public string ResourceKey { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public PermissionResourceType ResourceType { get; init; }

    public string Module { get; init; } = string.Empty;

    public string? PermissionName { get; init; }

    public string? ParentResourceKey { get; init; }

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "permissions.grant" };
}
