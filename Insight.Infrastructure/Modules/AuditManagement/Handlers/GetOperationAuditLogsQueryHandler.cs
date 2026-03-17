using Insight.Application.Modules.AuditManagement.Models;
using Insight.Application.Modules.AuditManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.AuditManagement.Handlers;

/// <summary>
/// 操作审计日志查询处理器。
/// </summary>
public sealed class GetOperationAuditLogsQueryHandler : IQueryHandler<GetOperationAuditLogsQuery, IPaginatedResult<AuditLogSummary>>
{
    /// <summary>
    /// 排除的事件前缀列表，用于过滤非操作类日志。
    /// </summary>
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
    /// 数据库上下文，用于访问审计日志。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化操作审计日志查询处理器。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    public GetOperationAuditLogsQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 处理操作审计日志查询并返回分页结果。
    /// </summary>
    /// <param name="query">操作审计日志查询条件。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>审计日志分页结果。</returns>
    public async Task<IResult<IPaginatedResult<AuditLogSummary>>> HandleAsync(GetOperationAuditLogsQuery query, CancellationToken cancellationToken = default)
    {
        IQueryable<SecurityAuditLog> source = _dbContext.SecurityAuditLogs.AsNoTracking()
            .Where(log => EF.Functions.Like(log.EventType, "%Command%"));

        foreach (string prefix in ExcludedEventPrefixes)
        {
            string excludedPattern = $"{prefix}%";
            source = source.Where(log => !EF.Functions.Like(log.EventType, excludedPattern));
        }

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
            source = source.Where(log => EF.Functions.Like(log.EventType, $"{eventType}%"));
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



