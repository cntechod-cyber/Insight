using Insight.Application.Interfaces;

namespace Insight.Tests.Behaviors;

public sealed class CombinedPolicyRequest : IAuthorizedRequest, IRequiredPermissionRequest
{
    public IReadOnlyCollection<string> RequiredRoles { get; } = new[] { "admin" };

    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "users.read" };
}
