namespace Insight.Models.Entities;

public class SecurityAuditLog : BaseEntity
{
    public int OutboxId { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string Payload { get; set; } = string.Empty;

    public DateTime LoggedAtUtc { get; set; }
}
