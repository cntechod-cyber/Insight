using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Events.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Insight.Web.Services;

public class AuditOutboxProcessor
{
    private readonly AppDbContext _dbContext;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<AuditOutboxProcessor> _logger;
    private readonly AuditOutboxOptions _options;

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

    public Task<int> ProcessBatchAsync(CancellationToken cancellationToken = default)
    {
        var batchSize = _options.BatchSize > 0 ? _options.BatchSize : 100;
        return ProcessBatchAsync(batchSize, cancellationToken);
    }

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

public sealed record AuditOutboxPublishedEvent(int OutboxId, string EventType, string Payload, DateTime ProcessedAtUtc);
