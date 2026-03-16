using Insight.Application.Modules.FeatureFlags.Models;

namespace Insight.Application.Core.Services;

/// <summary>
/// 模块权限目录占位实现。
/// </summary>
public sealed class ModulePermissionCatalog
{
    /// <summary>
    /// 权限定义集合。
    /// </summary>
    public IReadOnlyCollection<PermissionDefinition> Definitions { get; } = Array.Empty<PermissionDefinition>();
}



