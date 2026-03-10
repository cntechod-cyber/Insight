namespace Insight.Application.Modules.AuditManagement.Models;

public sealed record AuditLogSummary(
    int Id,
    int OutboxId,
    string EventType,
    string Payload,
    DateTime LoggedAtUtc,
    string PayloadHash,
    string PreviousChainHash,
    string ChainHash,
    string Signature,
    string SignatureAlgorithm);
