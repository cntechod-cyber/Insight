// @file test-register-event-handler.cs
// @description 应用服务注册测试事件处理器。

using Insight.Shared.Events.Interfaces;

namespace Insight.Tests.Extensions;

/// <summary>
/// 应用服务注册测试事件处理器。
/// </summary>
public class TestRegisterEventHandler : IEventHandler<TestRegisterEvent>
{
    /// <summary>
    /// 异步处理事件。
    /// </summary>
    /// <param name="event">事件对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的任务</returns>
    public Task HandleAsync(TestRegisterEvent @event, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
