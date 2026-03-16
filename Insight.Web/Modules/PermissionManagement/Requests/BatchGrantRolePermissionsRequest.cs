namespace Insight.Web.Modules.PermissionManagement.Requests;

/// <summary>
/// 批量授予角色权限请求模型。
/// </summary>
public sealed class BatchGrantRolePermissionsRequest
{
    /// <summary>
    /// 权限名称集合。
    /// </summary>
    public IReadOnlyCollection<string> PermissionNames { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 资源键集合。
    /// </summary>
    public IReadOnlyCollection<string> ResourceKeys { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 分配模式。
    /// </summary>
    public string Mode { get; init; } = "replace";

    /// <summary>
    /// 是否在资源范围内反选。
    /// </summary>
    public bool InverseSelection { get; init; }
}


