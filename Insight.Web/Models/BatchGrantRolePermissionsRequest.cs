namespace Insight.Web.Models;

/// <summary>
/// 批量授予角色权限请求模型。
/// </summary>
public sealed class BatchGrantRolePermissionsRequest
{
    /// <summary>
    /// 权限名称集合。
    /// </summary>
    public IReadOnlyCollection<string> PermissionNames { get; init; } = Array.Empty<string>();
}
