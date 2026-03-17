namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 系统安全检测事件查询条件。
/// </summary>
/// <param name="Page">页码，从 1 开始。</param>
/// <param name="PageSize">每页大小。</param>
/// <param name="Detector">检测器筛选条件。</param>
/// <param name="FromUtc">开始时间（UTC）。</param>
/// <param name="ToUtc">结束时间（UTC）。</param>
public sealed record SystemSecurityDetectionQueryCriteria(int Page, int PageSize, string? Detector, DateTime? FromUtc, DateTime? ToUtc);
