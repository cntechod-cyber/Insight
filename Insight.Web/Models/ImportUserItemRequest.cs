namespace Insight.Web.Models;

public sealed class ImportUserItemRequest
{
    public string UserId { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public IReadOnlyCollection<string> Roles { get; init; } = Array.Empty<string>();

    public string? PhoneNumber { get; init; }

    public string? AvatarUrl { get; init; }

    public int? DepartmentId { get; init; }

    public string? Password { get; init; }
}
