namespace Insight.Application.Modules.PermissionManagement.Models;

/// <summary>
/// 权限定义模型。
/// </summary>
/// <param name="Name">权限名称。</param>
/// <param name="Description">权限说明。</param>
/// <param name="Module">所属模块。</param>
public sealed record PermissionDefinition(string Name, string Description, string Module);


