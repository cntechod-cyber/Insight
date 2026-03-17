using Insight.Shared.Events.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Insight.Shared.Events.Implementations;

/// <summary>
/// 事件发布器实现，使用依赖注入容器分发事件到对应的处理器。
/// </summary>
public class EventPublisher : IEventPublisher
{
    /// <summary>
    /// 服务提供器，用于获取事件处理器。
    /// </summary>
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<EventPublisher> _logger;

    /// <summary>
    /// 初始化事件发布器实例。
    /// </summary>
    /// <param name="serviceProvider">服务提供器</param>
    /// <param name="logger">日志记录器</param>
    public EventPublisher(IServiceProvider serviceProvider, ILogger<EventPublisher> logger)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger;
    }

    /// <summary>
    /// 异步发布事件到所有已注册的事件处理器。
    /// </summary>
    /// <typeparam name="TEvent">事件类型</typeparam>
    /// <param name="event">要发布的事件对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的任务</returns>
    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : class
    {
        if (@event == null)
        {
            throw new ArgumentNullException(nameof(@event));
        }

        var eventType = typeof(TEvent);
        _logger.LogDebug("开始发布事件: {EventType}", eventType.Name);

        var handlers = _serviceProvider.GetServices(typeof(IEventHandler<>).MakeGenericType(eventType));
        List<Exception> failures = new();

        foreach (var handler in handlers)
        {
            if (handler is IEventHandler<TEvent> typedHandler)
            {
                try
                {
                    await typedHandler.HandleAsync(@event, cancellationToken);
                    _logger.LogDebug("事件 {EventType} 已发布到处理器 {HandlerType}",
                        eventType.Name,
                        typedHandler.GetType().Name);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "事件 {EventType} 处理器执行失败", eventType.Name);
                    failures.Add(ex);
                }
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException("事件发布存在处理失败。", failures);
        }
    }

    /// <summary>
    /// 异步发布事件并等待所有处理器执行完成。
    /// </summary>
    /// <typeparam name="TEvent">事件类型</typeparam>
    /// <param name="event">要发布的事件对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的任务</returns>
    public async Task PublishAndWaitAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : class
    {
        if (@event == null)
        {
            throw new ArgumentNullException(nameof(@event));
        }

        var eventType = typeof(TEvent);
        _logger.LogDebug("开始同步发布事件: {EventType}", eventType.Name);

        var handlers = _serviceProvider.GetServices(typeof(IEventHandler<>).MakeGenericType(eventType));
        var tasks = new List<Task>();

        foreach (var handler in handlers)
        {
            if (handler is IEventHandler<TEvent> typedHandler)
            {
                tasks.Add(typedHandler.HandleAsync(@event, cancellationToken));
            }
        }

        if (tasks.Count > 0)
        {
            await Task.WhenAll(tasks);
            _logger.LogDebug("事件 {EventType} 已同步发布到 {Count} 个处理器",
                eventType.Name,
                tasks.Count);
        }
    }
}
