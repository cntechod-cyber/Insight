using Insight.Application.Modules.PermissionManagement.Enums;

namespace Insight.Application.Modules.PermissionManagement.Models;

public sealed record RolePermissionTreeNode(
    string Id,
    string Name,
    string DisplayName,
    PermissionResourceType ResourceType,
    bool Selected,
    bool Indeterminate,
    IReadOnlyCollection<RolePermissionTreeNode> Children);
