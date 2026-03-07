namespace Insight.Web.Services;

public class AuditOutboxOptions
{
    public int BatchSize { get; set; } = 100;

    public int PollIntervalSeconds { get; set; } = 2;

    public int MaxRetryCount { get; set; } = 3;
}
