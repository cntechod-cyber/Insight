using Insight.Infrastructure.Modules.AuditOutbox.Models;

namespace Insight.Infrastructure.Modules.AuditOutbox.Interfaces;

/// <summary>
/// RabbitMQ 发布执行器接口。
/// </summary>
public interface IRabbitMqPublishExecutor
{
    /// <summary>
    /// 执行 RabbitMQ 消息发布。
    /// </summary>
    /// <param name="request">发布请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    Task PublishAsync(RabbitMqPublishRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// 探测 RabbitMQ 连接可用性。
    /// </summary>
    /// <param name="connectionString">RabbitMQ 连接字符串。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    Task ProbeAsync(string connectionString, CancellationToken cancellationToken = default);
}



