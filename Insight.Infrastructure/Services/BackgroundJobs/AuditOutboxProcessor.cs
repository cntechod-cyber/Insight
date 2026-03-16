using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models.Outbox;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Cryptography;
using Insight.Shared.Events.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.BackgroundJobs;

/// <summary>
/// 审计 Outbox 处理器。
/// </summary>
public class AuditOutboxProcessor
{
    /// <summary>
    /// 审计签名算法名称。
    /// </summary>
    private const string SignatureAlgorithm = "SHA256";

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
    /// 审计 Outbox 消息发布器。
    /// </summary>
    private readonly IAuditOutboxMessagePublisher? _auditOutboxMessagePublisher;

    /// <summary>
    /// 初始化审计 Outbox 处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="eventPublisher">事件发布器。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="options">Outbox 配置选项。</param>
    /// <param name="auditOutboxMessagePublisher">审计 Outbox 消息发布器。</param>
    public AuditOutboxProcessor(AppDbContext dbContext, IEventPublisher eventPublisher, ILogger<AuditOutboxProcessor> logger, IOptions<AuditOutboxOptions> options, IAuditOutboxMessagePublisher? auditOutboxMessagePublisher = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _eventPublisher = eventPublisher ?? throw new ArgumentNullException(nameof(eventPublisher));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _auditOutboxMessagePublisher = auditOutboxMessagePublisher;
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

        var now = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow;
        foreach (AuditLogOutbox candidate in candidates)
        {
            candidate.Status = OutboxStatus.Processing;
            candidate.UpdatedAt = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var processedCount = 0;
        string previousChainHash = await _dbContext.SecurityAuditLogs
            .OrderByDescending(x => x.Id)
            .Select(x => x.ChainHash)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        foreach (AuditLogOutbox item in candidates)
        {
            try
            {
                bool alreadyLogged = await _dbContext.SecurityAuditLogs
                    .AnyAsync(x => x.OutboxId == item.Id, cancellationToken);

                if (!alreadyLogged)
                {
                    SecurityAuditLog securityLog = BuildSecurityAuditLog(item, now, previousChainHash);
                    await _dbContext.SecurityAuditLogs.AddAsync(securityLog, cancellationToken);
                    previousChainHash = securityLog.ChainHash;
                }

                if (_auditOutboxMessagePublisher != null)
                {
                    AuditOutboxMessage message = new(item.Id, item.EventType, item.Payload, now);
                    await _auditOutboxMessagePublisher.PublishAsync(message, cancellationToken);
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

    /// <summary>
    /// 构建防篡改增强后的安全审计日志记录。
    /// </summary>
    /// <param name="item">待处理的 Outbox 项。</param>
    /// <param name="loggedAtUtc">记录时间。</param>
    /// <param name="previousChainHash">前一条链式哈希。</param>
    /// <returns>安全审计日志实体。</returns>
    private static SecurityAuditLog BuildSecurityAuditLog(AuditLogOutbox item, DateTime loggedAtUtc, string previousChainHash)
    {
        string payloadHash = HashHelper.Sha256(item.Payload);
        string rawChainContent = $"{item.Id}|{item.EventType}|{payloadHash}|{loggedAtUtc:O}|{previousChainHash}";
        string chainHash = HashHelper.Sha256(rawChainContent);
        string signature = HashHelper.Sha256($"{chainHash}|{item.EventType}|{item.Id}");

        return new SecurityAuditLog
        {
            OutboxId = item.Id,
            EventType = item.EventType,
            Payload = item.Payload,
            LoggedAtUtc = loggedAtUtc,
            PayloadHash = payloadHash,
            PreviousChainHash = previousChainHash,
            ChainHash = chainHash,
            Signature = signature,
            SignatureAlgorithm = SignatureAlgorithm,
            CreatedAt = loggedAtUtc
        };
    }
}




