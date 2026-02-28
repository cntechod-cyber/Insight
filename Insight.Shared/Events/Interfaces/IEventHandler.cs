namespace Insight.Shared.Events.Interfaces
{
    /// <summary>
    /// 事件处理器接口，定义事件处理的标准方法。
    /// </summary>
    /// <typeparam name="TEvent">事件类型</typeparam>
    public interface IEventHandler<TEvent>
        where TEvent : class
    {
        /// <summary>
        /// 异步处理事件。
        /// </summary>
        /// <param name="event">事件对象</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        Task HandleAsync(TEvent @event, CancellationToken cancellationToken = default);
    }
}
