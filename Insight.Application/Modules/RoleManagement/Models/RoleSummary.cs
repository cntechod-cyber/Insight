namespace Insight.Application.Modules.RoleManagement.Models;

public sealed record RoleSummary(string RoleName, string Status, string? Description, DateTime CreatedAtUtc);
