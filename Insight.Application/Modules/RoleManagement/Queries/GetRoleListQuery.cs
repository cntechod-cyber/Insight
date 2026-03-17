using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.RoleManagement.Queries;

/// <summary>
/// 获取角色列表查询，封装角色查询条件与权限要求。
/// </summary>
public sealed class GetRoleListQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 获取一个值，指示是否仅查询启用状态角色。
    /// </summary>
    public bool ActiveOnly { get; init; }

    /// <summary>
    /// 角色名称筛选。
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// 角色状态筛选。
    /// </summary>
    public string? Status { get; init; }

    /// <summary>
    /// 数据范围筛选。
    /// </summary>
    public string? DataScope { get; init; }

    /// <summary>
    /// 创建时间起始筛选（含）。
    /// </summary>
    public DateTime? CreatedFrom { get; init; }

    /// <summary>
    /// 创建时间结束筛选（含）。
    /// </summary>
    public DateTime? CreatedTo { get; init; }

    /// <summary>
    /// 名称或描述关键字搜索。
    /// </summary>
    public string? Keyword { get; init; }

    /// <summary>
    /// 页码，从 1 开始。
    /// </summary>
    public int Page { get; init; } = 1;

    /// <summary>
    /// 每页大小。
    /// </summary>
    public int PageSize { get; init; } = 20;

    /// <summary>
    /// 获取一个值，指示当前请求是否需要认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 获取执行请求所需角色集合。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    /// <summary>
    /// 获取执行请求所需权限集合。
    /// </summary>
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "roles.read" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "RoleManagement";
}


