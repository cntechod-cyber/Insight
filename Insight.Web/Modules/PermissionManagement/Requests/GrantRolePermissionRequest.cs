namespace Insight.Web.Modules.PermissionManagement.Requests;

/// <summary>
/// 授予角色权限请求模型。
/// </summary>
public sealed class GrantRolePermissionRequest
{
    /// <summary>
    /// 角色名称。
    /// </summary>
    public string RoleName { get; init; } = string.Empty;

    /// <summary>
    /// 权限名称。
    /// </summary>
    public string PermissionName { get; init; } = string.Empty;
}


