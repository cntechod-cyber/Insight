using Insight.Application.Core.Messaging.Commands;
using Insight.Application.Core.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.Extensions.Logging;

namespace Insight.Application.Core.Behaviors;

/// <summary>
/// 事务行为，处理请求的事务管理。
/// </summary>
/// <typeparam name="TRequest">请求类型</typeparam>
/// <typeparam name="TResponse">响应类型</typeparam>
public class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    /// <summary>
    /// 日志记录器，用于输出事务行为日志。
    /// </summary>
    private readonly ILogger<TransactionBehavior<TRequest, TResponse>> _logger;
    /// <summary>
    /// 事务管理器，用于管理数据库事务。
    /// </summary>
    private readonly ITransactionManager _transactionManager;

    /// <summary>
    /// 初始化事务行为实例。
    /// </summary>
    /// <param name="logger">日志记录器</param>
    /// <param name="transactionManager">事务管理器</param>
    public TransactionBehavior(ILogger<TransactionBehavior<TRequest, TResponse>> logger, ITransactionManager transactionManager)
    {
        _logger = logger;
        _transactionManager = transactionManager;
    }

    /// <summary>
    /// 异步处理请求或调用下一个处理程序，管理事务生命周期。
    /// </summary>
    /// <param name="request">请求对象</param>
    /// <param name="next">下一个处理程序的委托</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的响应结果</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (request is not BaseCommand)
        {
            return await next();
        }

        _logger.LogDebug("TransactionBehavior starting transaction for {RequestType}", typeof(TRequest).Name);

        var executor = _transactionManager.CreateExecutor();
        return await executor.ExecuteAsync(async () =>
        {
            await _transactionManager.BeginTransactionAsync(cancellationToken);
            try
            {
                var response = await next();
                await _transactionManager.SaveChangesAsync(cancellationToken);
                await _transactionManager.CommitTransactionAsync(cancellationToken);
                return response;
            }
            catch (Exception)
            {
                try
                {
                    await _transactionManager.RollbackTransactionAsync(cancellationToken);
                }
                catch (Exception rollbackException)
                {
                    _logger.LogError(
                        rollbackException,
                        "TransactionBehavior rollback failed for {RequestType}",
                        typeof(TRequest).Name);
                }

                throw;
            }
        });
    }
}



