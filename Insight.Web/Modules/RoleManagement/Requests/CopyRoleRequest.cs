namespace Insight.Web.Modules.RoleManagement.Requests;

/// <summary>
/// 复制角色请求模型。
/// </summary>
public sealed class CopyRoleRequest
{
    /// <summary>
    /// 新角色名称。
    /// </summary>
    public string NewRoleName { get; init; } = string.Empty;

    /// <summary>
    /// 新角色描述。
    /// </summary>
    public string? Description { get; init; }
}


