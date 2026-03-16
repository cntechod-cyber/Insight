namespace Insight.Web.Modules.RoleManagement.Requests;

/// <summary>
/// 创建角色请求模型。
/// </summary>
public sealed class CreateRoleRequest
{
    /// <summary>
    /// 角色名称。
    /// </summary>
    public string RoleName { get; init; } = string.Empty;

    /// <summary>
    /// 角色描述。
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// 数据范围（Self/Department/All）。
    /// </summary>
    public string? DataScope { get; init; }
}


