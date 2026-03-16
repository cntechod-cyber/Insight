namespace Insight.Web.Modules.DepartmentManagement.Requests;

/// <summary>
/// 创建部门请求。
/// </summary>
public sealed class CreateDepartmentRequest
{
    /// <summary>
    /// 部门编码。
    /// </summary>
    public string DepartmentCode { get; init; } = string.Empty;

    /// <summary>
    /// 部门名称。
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 上级部门标识。
    /// </summary>
    public int? ParentId { get; init; }
}


