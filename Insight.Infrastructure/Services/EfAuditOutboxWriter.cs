using Insight.Application.Interfaces;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;

namespace Insight.Infrastructure.Services;

public class EfAuditOutboxWriter : IAuditOutboxWriter
{
    private readonly AppDbContext _dbContext;

    public EfAuditOutboxWriter(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task WriteAsync(string eventType, string payload, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        ArgumentNullException.ThrowIfNull(payload);

        var utcNow = DateTime.UtcNow;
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
