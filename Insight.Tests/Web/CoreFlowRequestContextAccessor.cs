using Insight.Application.Interfaces;

namespace Insight.Tests.Web;

public sealed class CoreFlowRequestContextAccessor : IRequestContextAccessor
{
    public CoreFlowRequestContextAccessor(string? userId, IReadOnlyCollection<string> roles, string traceId, bool isAuthenticated)
    {
        UserId = userId;
        Roles = roles;
        TraceId = traceId;
        IsAuthenticated = isAuthenticated;
    }

    public bool IsAuthenticated { get; }

    public string? UserId { get; }

    public IReadOnlyCollection<string> Roles { get; }

    public string TraceId { get; }
}
