namespace Insight.Shared.Events.Abstracts
{
    /// <summary>
    /// 事件处理器基类，提供事件处理的标准接口。
    /// </summary>
    /// <typeparam name="TEvent">事件类型</typeparam>
    public abstract class EventHandlerBase<TEvent> : Interfaces.IEventHandler<TEvent>
        where TEvent : class
    {
        /// <summary>
        /// 异步处理事件。
        /// </summary>
        /// <param name="event">事件对象</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        public abstract Task HandleAsync(TEvent @event, CancellationToken cancellationToken = default);
    }
}
