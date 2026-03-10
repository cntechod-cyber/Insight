using Insight.Application.Modules.PermissionManagement.Enums;

namespace Insight.Application.Modules.PermissionManagement.Models;

/// <summary>
/// 权限资源摘要信息。
/// </summary>
/// <param name="ResourceKey">资源唯一键。</param>
/// <param name="Name">资源名称。</param>
/// <param name="DisplayName">资源显示名称。</param>
/// <param name="ResourceType">资源类型。</param>
/// <param name="Module">所属模块标识。</param>
/// <param name="PermissionName">权限名称。</param>
/// <param name="ParentResourceKey">上级资源键。</param>
/// <param name="CreatedAtUtc">创建时间（UTC）。</param>
public sealed record PermissionResourceSummary(
    string ResourceKey,
    string Name,
    string DisplayName,
    PermissionResourceType ResourceType,
    string Module,
    string? PermissionName,
    string? ParentResourceKey,
    DateTime CreatedAtUtc);
