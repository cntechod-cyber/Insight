namespace Insight.Web.Models;

/// <summary>
/// 类型定义。
/// </summary>
public sealed class UpdateDepartmentRequest
{
    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? DepartmentCode { get; init; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// 属性定义。
    /// </summary>
    public int? ParentId { get; init; }
}
