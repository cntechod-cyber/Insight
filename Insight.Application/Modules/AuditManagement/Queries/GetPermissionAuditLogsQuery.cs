using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.AuditManagement.Queries;

/// <summary>
/// 权限审计日志查询请求。
/// </summary>
public sealed class GetPermissionAuditLogsQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 查询起始时间（UTC）。
    /// </summary>
    public DateTime? FromUtc { get; init; }

    /// <summary>
    /// 查询结束时间（UTC）。
    /// </summary>
    public DateTime? ToUtc { get; init; }

    /// <summary>
    /// 关键字过滤条件。
    /// </summary>
    public string? Keyword { get; init; }

    /// <summary>
    /// 事件类型过滤条件。
    /// </summary>
    public string? EventType { get; init; }

    /// <summary>
    /// 用户账号过滤条件。
    /// </summary>
    public string? UserId { get; init; }

    /// <summary>
    /// 追踪标识过滤条件。
    /// </summary>
    public string? TraceId { get; init; }

    /// <summary>
    /// 页码，从 1 开始。
    /// </summary>
    public int Page { get; init; } = 1;

    /// <summary>
    /// 每页数量。
    /// </summary>
    public int PageSize { get; init; } = 20;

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
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "audits.read" };

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "AuditManagement";
}


