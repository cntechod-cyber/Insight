using Insight.Application.Interfaces;

namespace Insight.Tests.Web;

public sealed class CoreFlowRequestContextAccessor : IRequestContextAccessor
{
    public CoreFlowRequestContextAccessor(string? userId, IReadOnlyCollection<string> roles, string traceId)
    {
        UserId = userId;
        Roles = roles;
        TraceId = traceId;
    }

    public string? UserId { get; }

    public IReadOnlyCollection<string> Roles { get; }

    public string TraceId { get; }
}
