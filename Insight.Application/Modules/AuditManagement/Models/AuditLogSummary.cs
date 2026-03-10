namespace Insight.Application.Modules.AuditManagement.Models;

/// <summary>
/// 审计日志摘要信息。
/// </summary>
/// <param name="Id">日志标识。</param>
/// <param name="OutboxId">发件箱记录标识。</param>
/// <param name="EventType">事件类型。</param>
/// <param name="Payload">事件负载。</param>
/// <param name="LoggedAtUtc">记录时间（UTC）。</param>
/// <param name="PayloadHash">负载哈希。</param>
/// <param name="PreviousChainHash">上一个链哈希。</param>
/// <param name="ChainHash">链哈希。</param>
/// <param name="Signature">签名内容。</param>
/// <param name="SignatureAlgorithm">签名算法。</param>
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
