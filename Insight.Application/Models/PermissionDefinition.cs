namespace Insight.Application.Models;

/// <summary>
/// 权限定义模型。
/// </summary>
/// <param name="name">权限名称。</param>
/// <param name="description">权限说明。</param>
/// <param name="module">所属模块。</param>
public sealed record PermissionDefinition(string Name, string Description, string Module);
