using Insight.Shared.Results.Interfaces;

namespace Insight.Application.Core.Messaging.Commands;

/// <summary>
/// 命令总线接口，用于分发命令到对应的处理器。
/// </summary>
public interface ICommandBus
{
    /// <summary>
    /// 异步发送命令进行处理。
    /// </summary>
    /// <typeparam name="TCommand">命令类型</typeparam>
    /// <typeparam name="TResult">处理结果类型</typeparam>
    /// <param name="command">命令对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>处理结果</returns>
    Task<IResult<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default) where TCommand : class;

    /// <summary>
    /// 异步发送命令进行处理（无返回值）。
    /// </summary>
    /// <typeparam name="TCommand">命令类型</typeparam>
    /// <param name="command">命令对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的任务</returns>
    Task SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default) where TCommand : class;
}


