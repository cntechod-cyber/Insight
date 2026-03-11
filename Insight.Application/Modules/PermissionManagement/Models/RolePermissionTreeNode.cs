using Insight.Application.Modules.PermissionManagement.Enums;

namespace Insight.Application.Modules.PermissionManagement.Models;

/// <summary>
/// 角色权限树节点，用于表示角色权限层级关系。
/// </summary>
/// <param name="Id">权限资源标识。</param>
/// <param name="Name">权限资源名称。</param>
/// <param name="DisplayName">权限资源显示名称。</param>
/// <param name="ResourceType">权限资源类型。</param>
/// <param name="Selected">是否被选中。</param>
/// <param name="Indeterminate">是否处于不确定状态（部分子项被选中）。</param>
/// <param name="Children">子节点集合。</param>
public sealed record RolePermissionTreeNode(string Id, string Name, string DisplayName, PermissionResourceType ResourceType, bool Selected, bool Indeterminate, IReadOnlyCollection<RolePermissionTreeNode> Children);
