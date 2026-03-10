namespace Insight.Application.Modules.UserManagement.Models;

public sealed record ImportUserItem(
    string UserId,
    string DisplayName,
    string Email,
    IReadOnlyCollection<string> Roles,
    string? PhoneNumber,
    string? AvatarUrl,
    int? DepartmentId,
    string? Password);
