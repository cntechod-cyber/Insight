using Insight.Application.Modules.PermissionManagement.Enums;

namespace Insight.Application.Modules.PermissionManagement.Models;

public sealed record PermissionResourceSummary(
    string ResourceKey,
    string Name,
    string DisplayName,
    PermissionResourceType ResourceType,
    string Module,
    string? PermissionName,
    string? ParentResourceKey,
    DateTime CreatedAtUtc);
