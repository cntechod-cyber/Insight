namespace Insight.Application.Interfaces;

public interface IAuditOutboxWriter
{
    Task WriteAsync(string eventType, string payload, CancellationToken cancellationToken = default);
}
