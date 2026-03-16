namespace Insight.Web.Modules.RoleManagement.Requests;

/// <summary>
/// 更新角色请求模型。
/// </summary>
public sealed class UpdateRoleRequest
{
    /// <summary>
    /// 新角色名称。
    /// </summary>
    public string? NewRoleName { get; init; }

    /// <summary>
    /// 新角色描述。
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// 数据范围（Self/Department/All）。
    /// </summary>
    public string? DataScope { get; init; }
}


