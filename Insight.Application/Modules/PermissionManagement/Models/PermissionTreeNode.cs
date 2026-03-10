using Insight.Application.Modules.PermissionManagement.Enums;

namespace Insight.Application.Modules.PermissionManagement.Models;

/// <summary>
/// 权限树节点模型。
/// </summary>
/// <param name="Id">节点标识。</param>
/// <param name="Name">节点名称。</param>
/// <param name="DisplayName">节点显示名称。</param>
/// <param name="ResourceType">资源类型。</param>
/// <param name="Children">子节点集合。</param>
public sealed record PermissionTreeNode(
    string Id,
    string Name,
    string DisplayName,
    PermissionResourceType ResourceType,
    IReadOnlyCollection<PermissionTreeNode> Children);
