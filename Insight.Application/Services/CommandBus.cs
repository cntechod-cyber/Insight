using Insight.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Insight.Application.Services;

/// <summary>
/// 命令总线实现，统一命令分发入口。
/// </summary>
public class CommandBus : ICommandBus
{
    /// <summary>
    /// 服务提供器，用于解析命令处理器。
    /// </summary>
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// 初始化命令总线实例。
    /// </summary>
    /// <param name="serviceProvider">服务提供器</param>
    public CommandBus(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    /// <summary>
    /// 异步发送命令并返回处理结果。
    /// </summary>
    /// <typeparam name="TCommand">命令类型</typeparam>
    /// <typeparam name="TResult">结果类型</typeparam>
    /// <param name="command">命令对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>处理结果</returns>
    public async Task<dynamic> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default) where TCommand : class
    {
        if (command == null)
        {
            throw new ArgumentNullException(nameof(command));
        }

        var handler = _serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResult>>();
        return await handler.HandleAsync(command, cancellationToken);
    }

    /// <summary>
    /// 异步发送无返回值命令。
    /// </summary>
    /// <typeparam name="TCommand">命令类型</typeparam>
    /// <param name="command">命令对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的任务</returns>
    public async Task SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default) where TCommand : class
    {
        if (command == null)
        {
            throw new ArgumentNullException(nameof(command));
        }

        var handler = _serviceProvider.GetRequiredService<ICommandHandler<TCommand>>();
        await handler.HandleAsync(command, cancellationToken);
    }
}
