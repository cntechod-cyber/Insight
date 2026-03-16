using Insight.Shared.Results.Interfaces;

namespace Insight.Application.Core.Messaging.Commands;

/// <summary>
/// 命令处理器接口，定义命令的处理规范。
/// </summary>
/// <typeparam name="TCommand">命令类型</typeparam>
/// <typeparam name="TResult">结果类型</typeparam>
public interface ICommandHandler<in TCommand, TResult> where TCommand : class
{
    /// <summary>
    /// 异步处理命令。
    /// </summary>
    /// <param name="command">命令对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>处理结果</returns>
    Task<IResult<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}


