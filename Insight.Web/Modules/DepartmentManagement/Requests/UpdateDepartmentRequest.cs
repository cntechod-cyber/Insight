namespace Insight.Web.Modules.DepartmentManagement.Requests;

/// <summary>
/// 更新部门请求。
/// </summary>
public sealed class UpdateDepartmentRequest
{
    /// <summary>
    /// 部门编码。
    /// </summary>
    public string? DepartmentCode { get; init; }

    /// <summary>
    /// 部门名称。
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// 上级部门标识。
    /// </summary>
    public int? ParentId { get; init; }
}


