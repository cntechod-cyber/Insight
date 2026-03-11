using Insight.Application.Interfaces;
using Insight.Application.Modules.AuditManagement.Models;
using Insight.Application.Modules.AuditManagement.Queries;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 类型定义。
/// </summary>
public sealed class GetOperationAuditLogsQueryHandler : IQueryHandler<GetOperationAuditLogsQuery, IPaginatedResult<AuditLogSummary>>
{
    private static readonly string[] ExcludedEventPrefixes =
    [
        "CreateRoleCommand",
        "UpdateRoleCommand",
        "EnableRoleCommand",
        "DisableRoleCommand",
        "DeleteRoleCommand",
        "CopyRoleCommand",
        "GrantRolePermissionCommand",
        "RevokeRolePermissionCommand",
        "BatchGrantRolePermissionsCommand",
        "UpsertPermissionResourceCommand",
        "LoginUserCommand",
        "SsoLoginCommand",
        "RequestLoginChallengeCommand",
        "LogoutUserCommand",
        "ForceLogoutUserCommand"
    ];

    /// <summary>
    /// 私有字段。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 方法定义。
    /// </summary>
    public GetOperationAuditLogsQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IResult<IPaginatedResult<AuditLogSummary>>> HandleAsync(GetOperationAuditLogsQuery query, CancellationToken cancellationToken = default)
    {
        IQueryable<SecurityAuditLog> source = _dbContext.SecurityAuditLogs.AsNoTracking()
            .Where(log => log.EventType.Contains("Command"))
            .Where(log => !ExcludedEventPrefixes.Any(prefix => log.EventType.StartsWith(prefix)));

        if (query.FromUtc.HasValue)
        {
            source = source.Where(log => log.LoggedAtUtc >= query.FromUtc.Value);
        }

        if (query.ToUtc.HasValue)
        {
            source = source.Where(log => log.LoggedAtUtc <= query.ToUtc.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string keyword = query.Keyword.Trim();
            source = source.Where(log => log.EventType.Contains(keyword) || log.Payload.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(query.EventType))
        {
            string eventType = query.EventType.Trim();
            source = source.Where(log => log.EventType.StartsWith(eventType));
        }

        if (!string.IsNullOrWhiteSpace(query.UserId))
        {
            string userToken = $"\"UserId\":\"{query.UserId.Trim()}\"";
            source = source.Where(log => log.Payload.Contains(userToken));
        }

        if (!string.IsNullOrWhiteSpace(query.TraceId))
        {
            string traceToken = $"\"TraceId\":\"{query.TraceId.Trim()}\"";
            source = source.Where(log => log.Payload.Contains(traceToken));
        }

        int page = query.Page < 1 ? 1 : query.Page;
        int pageSize = query.PageSize <= 0 ? 20 : Math.Min(query.PageSize, 100);
        int totalCount = await source.CountAsync(cancellationToken);

        List<AuditLogSummary> items = await source
            .OrderByDescending(log => log.LoggedAtUtc)
            .ThenByDescending(log => log.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(log => new AuditLogSummary(
                log.Id,
                log.OutboxId,
                log.EventType,
                log.Payload,
                log.LoggedAtUtc,
                log.PayloadHash,
                log.PreviousChainHash,
                log.ChainHash,
                log.Signature,
                log.SignatureAlgorithm))
            .ToListAsync(cancellationToken);

        IPaginatedResult<AuditLogSummary> result = new PaginatedResult<AuditLogSummary>(
            items,
            page - 1,
            pageSize,
            totalCount);
        return Result<IPaginatedResult<AuditLogSummary>>.Success(result);
    }
}
