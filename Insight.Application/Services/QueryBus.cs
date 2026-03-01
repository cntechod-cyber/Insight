using Insight.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ApplicationException = Insight.Application.Exceptions.ApplicationException;

namespace Insight.Application.Services;

/// <summary>
/// 查询总线实现，统一查询分发入口。
/// </summary>
public class QueryBus : IQueryBus
{
    /// <summary>
    /// 服务提供器，用于解析查询处理器。
    /// </summary>
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// 初始化查询总线实例。
    /// </summary>
    /// <param name="serviceProvider">服务提供器</param>
    public QueryBus(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    /// <summary>
    /// 异步发送查询并返回查询结果。
    /// </summary>
    /// <typeparam name="TQuery">查询类型</typeparam>
    /// <typeparam name="TResult">结果类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>查询结果</returns>
    public async Task<TResult?> SendAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default) where TQuery : class
    {
        if (query == null)
        {
            throw new ArgumentNullException(nameof(query));
        }

        var handler = _serviceProvider.GetRequiredService<IQueryHandler<TQuery, TResult>>();
        var result = await handler.HandleAsync(query, cancellationToken);

        if (result == null)
        {
            return default;
        }

        if (!result.IsSuccess)
        {
            throw new ApplicationException(result.ErrorMessage ?? "Query failed.", result.ErrorCode ?? "QUERY_FAILED");
        }

        return result.Value;
    }
}
