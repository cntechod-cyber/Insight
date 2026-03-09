using Insight.Models.Enums;

namespace Insight.Models.Entities;

public class RoleDefinition : BaseEntity
{
    public string RoleName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public RoleStatus Status { get; set; } = RoleStatus.Active;
}
