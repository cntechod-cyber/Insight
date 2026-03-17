using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Shared.Pagination.Interfaces;

namespace Insight.Application.Modules.SystemManagement.Queries;

/// <summary>
/// 获取运行时保护事件分页列表查询。
/// </summary>
public sealed class GetRuntimeProtectionEventsQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, ISystemProtectionAwareRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 页码，从 1 开始。
    /// </summary>
    public int Page { get; init; } = 1;

    /// <summary>
    /// 每页大小。
    /// </summary>
    public int PageSize { get; init; } = 10;

    /// <summary>
    /// 事件类型筛选条件。
    /// </summary>
    public RuntimeProtectionEventKind? EventKind { get; init; }

    /// <summary>
    /// 组件名称筛选条件。
    /// </summary>
    public string? ComponentName { get; init; }

    /// <summary>
    /// 模块名称筛选条件。
    /// </summary>
    public string? EventModuleName { get; init; }

    /// <summary>
    /// 事件开始时间（UTC）。
    /// </summary>
    public DateTime? FromUtc { get; init; }

    /// <summary>
    /// 事件结束时间（UTC）。
    /// </summary>
    public DateTime? ToUtc { get; init; }

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 执行该查询所需角色。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = new[] { "admin" };

    /// <summary>
    /// 当前请求对应的系统保护操作类型。
    /// </summary>
    public SystemProtectionOperationKind ProtectionOperationKind => SystemProtectionOperationKind.Control;

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "SystemManagement";
}
