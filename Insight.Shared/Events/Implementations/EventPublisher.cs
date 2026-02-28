using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Insight.Shared.Events.Implementations
{
    /// <summary>
    /// 事件发布器实现，基于事件处理器集合提供事件发布功能。
    /// </summary>
    public class EventPublisher : Interfaces.IEventPublisher
    {
        /// <summary>
        /// 事件处理器服务提供程序，用于获取事件处理器实例。
        /// </summary>
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// 日志记录器。
        /// </summary>
        private readonly ILogger<EventPublisher> _logger;

        /// <summary>
        /// 初始化事件发布器实例。
        /// </summary>
        /// <param name="serviceProvider">服务提供程序</param>
        /// <param name="logger">日志记录器</param>
        public EventPublisher(IServiceProvider serviceProvider, ILogger<EventPublisher> logger)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _logger = logger;
        }

        /// <inheritdoc/>
        public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
            where TEvent : class
        {
            if (@event == null)
            {
                throw new ArgumentNullException(nameof(@event));
            }

            _ = Task.Run(async () =>
            {
                await PublishInternalAsync(@event, cancellationToken);
            }, cancellationToken);

            _logger.LogDebug("事件已发布: {EventType}", typeof(TEvent).Name);
        }

        /// <inheritdoc/>
        public async Task PublishAndWaitAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
            where TEvent : class
        {
            if (@event == null)
            {
                throw new ArgumentNullException(nameof(@event));
            }

            await PublishInternalAsync(@event, cancellationToken);
            _logger.LogDebug("事件已发布并等待处理完成: {EventType}", typeof(TEvent).Name);
        }

        /// <summary>
        /// 内部事件发布逻辑。
        /// </summary>
        private async Task PublishInternalAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
            where TEvent : class
        {
            var handlerType = typeof(Interfaces.IEventHandler<>).MakeGenericType(typeof(TEvent));
            var handlers = _serviceProvider.GetServices(handlerType);

            foreach (var handler in handlers)
            {
                if (handler == null)
                {
                    continue;
                }

                try
                {
                    var handleMethod = handlerType.GetMethod(nameof(Interfaces.IEventHandler<object>.HandleAsync));
                    await (Task)handleMethod!.Invoke(handler, new object[] { @event, cancellationToken })!;
                    _logger.LogDebug("事件处理器执行成功: {HandlerType}", handler.GetType().Name);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "事件处理器执行失败: {HandlerType}", handler.GetType().Name);
                }
            }
        }
    }
}
