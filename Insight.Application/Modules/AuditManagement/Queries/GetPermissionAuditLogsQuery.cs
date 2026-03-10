using Insight.Application.Interfaces;
using Insight.Application.Queries;

namespace Insight.Application.Modules.AuditManagement.Queries;

public sealed class GetPermissionAuditLogsQuery : BaseQuery, IAuthenticatedRequest, IAuthorizedRequest, IRequiredPermissionRequest
{
    public DateTime? FromUtc { get; init; }

    public DateTime? ToUtc { get; init; }

    public string? Keyword { get; init; }

    public string? EventType { get; init; }

    public string? UserId { get; init; }

    public string? TraceId { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 20;

    public bool RequireAuthentication => true;

    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "audits.read" };
}
