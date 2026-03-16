using Insight.Application.Core.Interfaces;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;

namespace Insight.Infrastructure.Modules.AuditOutbox.Services;

/// <summary>
/// 基于 Entity Framework Core 的审计 Outbox 写入器。
/// </summary>
public class EfAuditOutboxWriter : IAuditOutboxWriter
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化审计 Outbox 写入器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public EfAuditOutboxWriter(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 写入待处理审计事件到 Outbox。
    /// </summary>
    /// <param name="eventType">事件类型。</param>
    /// <param name="payload">事件负载。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task WriteAsync(string eventType, string payload, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        ArgumentNullException.ThrowIfNull(payload);

        var utcNow = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow;
        var entry = new AuditLogOutbox
        {
            EventType = eventType,
            Payload = payload,
            CreatedAtUtc = utcNow,
            Status = OutboxStatus.Pending,
            CreatedAt = utcNow
        };

        await _dbContext.AuditLogOutboxes.AddAsync(entry, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}



