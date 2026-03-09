namespace Insight.Web.Models;

public sealed class UpdateUserRequest
{
    public string? DisplayName { get; init; }

    public string? Email { get; init; }

    public IReadOnlyCollection<string>? Roles { get; init; }
}
