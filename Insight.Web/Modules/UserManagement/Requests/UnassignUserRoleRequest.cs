namespace Insight.Web.Modules.UserManagement.Requests;

/// <summary>
/// 解除用户角色请求。
/// </summary>
public sealed class UnassignUserRoleRequest
{
    /// <summary>
    /// 角色名称。
    /// </summary>
    public string RoleName { get; init; } = string.Empty;
}


