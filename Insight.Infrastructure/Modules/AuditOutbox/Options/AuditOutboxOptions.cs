namespace Insight.Infrastructure.Modules.AuditOutbox.Options;

/// <summary>
/// 审计 Outbox 处理配置。
/// </summary>
public class AuditOutboxOptions
{
    /// <summary>
    /// 每批处理数量。
    /// </summary>
    public int BatchSize { get; set; } = 100;

    /// <summary>
    /// 轮询间隔秒数。
    /// </summary>
    public int PollIntervalSeconds { get; set; } = 2;

    /// <summary>
    /// 最大重试次数。
    /// </summary>
    public int MaxRetryCount { get; set; } = 3;
}


