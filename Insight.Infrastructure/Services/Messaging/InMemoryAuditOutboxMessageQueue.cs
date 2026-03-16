using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models.Outbox;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.Messaging;

/// <summary>
/// 基于内存通道的审计 Outbox 消息队列实现。
/// </summary>
public sealed class InMemoryAuditOutboxMessageQueue : IAuditOutboxMessagePublisher, IAuditOutboxMessageConsumer
{
    /// <summary>
    /// 内存消息通道。
    /// </summary>
    private readonly Channel<AuditOutboxMessage> _channel;

    /// <summary>
    /// 初始化内存审计消息队列实例。
    /// </summary>
    public InMemoryAuditOutboxMessageQueue()
    {
        _channel = Channel.CreateUnbounded<AuditOutboxMessage>(new UnboundedChannelOptions
        {
            SingleReader = false,
            SingleWriter = false
        });
    }

    /// <summary>
    /// 发布审计 Outbox 消息到内存通道。
    /// </summary>
    /// <param name="message">待发布消息。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public Task PublishAsync(AuditOutboxMessage message, CancellationToken cancellationToken = default)
    {
        return _channel.Writer.WriteAsync(message, cancellationToken).AsTask();
    }

    /// <summary>
    /// 持续从内存通道消费审计 Outbox 消息。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>异步消息序列。</returns>
    public async IAsyncEnumerable<AuditOutboxMessage> ConsumeAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (AuditOutboxMessage message in _channel.Reader.ReadAllAsync(cancellationToken))
        {
            yield return message;
        }
    }
}




