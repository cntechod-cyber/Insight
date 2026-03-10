namespace Insight.Application.Modules.DepartmentManagement.Models;

/// <summary>
/// 部门摘要信息。
/// </summary>
/// <param name="Id">部门标识。</param>
/// <param name="DepartmentCode">部门编码。</param>
/// <param name="Name">部门名称。</param>
/// <param name="ParentId">上级部门标识。</param>
/// <param name="IsActive">是否启用。</param>
/// <param name="CreatedAt">创建时间。</param>
public sealed record DepartmentSummary(
    int Id,
    string DepartmentCode,
    string Name,
    int? ParentId,
    bool IsActive,
    DateTime CreatedAt);
