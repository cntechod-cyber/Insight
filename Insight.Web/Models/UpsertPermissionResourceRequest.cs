using Insight.Application.Modules.PermissionManagement.Enums;

namespace Insight.Web.Models;

public sealed class UpsertPermissionResourceRequest
{
    public string ResourceKey { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public PermissionResourceType ResourceType { get; init; }

    public string Module { get; init; } = string.Empty;

    public string? PermissionName { get; init; }

    public string? ParentResourceKey { get; init; }
}
