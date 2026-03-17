using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.DepartmentManagement.Commands;

/// <summary>
/// 更新部门命令。
/// </summary>
public sealed class UpdateDepartmentCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 部门标识。
    /// </summary>
    public int Id { get; init; }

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

    /// <summary>
    /// 是否需要身份认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 必需的角色集合。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    /// <summary>
    /// 必需的权限集合。
    /// </summary>
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "departments.write" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "DepartmentManagement";
}


