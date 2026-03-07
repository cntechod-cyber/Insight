using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Events.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Insight.Web.Services;

/// <summary>
/// 审计 Outbox 处理器。
/// </summary>
public class AuditOutboxProcessor
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 事件发布器。
    /// </summary>
    private readonly IEventPublisher _eventPublisher;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<AuditOutboxProcessor> _logger;

    /// <summary>
    /// Outbox 配置选项。
    /// </summary>
    private readonly AuditOutboxOptions _options;

    /// <summary>
    /// 初始化审计 Outbox 处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="eventPublisher">事件发布器。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="options">Outbox 配置选项。</param>
    public AuditOutboxProcessor(
        AppDbContext dbContext,
        IEventPublisher eventPublisher,
        ILogger<AuditOutboxProcessor> logger,
        IOptions<AuditOutboxOptions> options)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _eventPublisher = eventPublisher ?? throw new ArgumentNullException(nameof(eventPublisher));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// 按默认批量大小处理一批 Outbox 记录。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>本次处理成功的记录数。</returns>
    public Task<int> ProcessBatchAsync(CancellationToken cancellationToken = default)
    {
        var batchSize = _options.BatchSize > 0 ? _options.BatchSize : 100;
        return ProcessBatchAsync(batchSize, cancellationToken);
    }

    /// <summary>
    /// 按指定批量大小处理一批 Outbox 记录。
    /// </summary>
    /// <param name="batchSize">批量大小。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>本次处理成功的记录数。</returns>
    public async Task<int> ProcessBatchAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        if (batchSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(batchSize));
        }

        var maxRetryCount = _options.MaxRetryCount > 0 ? _options.MaxRetryCount : 1;
        List<AuditLogOutbox> candidates = await _dbContext.AuditLogOutboxes
            .Where(x => x.Status == OutboxStatus.Pending || (x.Status == OutboxStatus.Failed && x.RetryCount < maxRetryCount))
            .OrderBy(x => x.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            return 0;
        }

        var now = DateTime.UtcNow;
        foreach (AuditLogOutbox candidate in candidates)
        {
            candidate.Status = OutboxStatus.Processing;
            candidate.UpdatedAt = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var processedCount = 0;
        foreach (AuditLogOutbox item in candidates)
        {
            try
            {
                bool alreadyLogged = await _dbContext.SecurityAuditLogs
                    .AnyAsync(x => x.OutboxId == item.Id, cancellationToken);

                if (!alreadyLogged)
                {
                    await _dbContext.SecurityAuditLogs.AddAsync(new SecurityAuditLog
                    {
                        OutboxId = item.Id,
                        EventType = item.EventType,
                        Payload = item.Payload,
                        LoggedAtUtc = now,
                        CreatedAt = now
                    }, cancellationToken);
                }

                await _eventPublisher.PublishAsync(
                    new AuditOutboxPublishedEvent(item.Id, item.EventType, item.Payload, now),
                    cancellationToken);

                item.Status = OutboxStatus.Completed;
                item.ProcessedAtUtc = now;
                item.LastError = null;
                item.UpdatedAt = now;
                processedCount++;
            }
            catch (Exception ex)
            {
                item.RetryCount++;
                item.Status = item.RetryCount >= maxRetryCount ? OutboxStatus.DeadLetter : OutboxStatus.Failed;
                item.LastError = ex.Message.Length <= 1024 ? ex.Message : ex.Message[..1024];
                item.UpdatedAt = now;
                _logger.LogError(ex, "Process outbox failed. OutboxId={OutboxId}", item.Id);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return processedCount;
    }
}
