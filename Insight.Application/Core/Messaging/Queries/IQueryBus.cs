namespace Insight.Application.Core.Messaging.Queries;

/// <summary>
/// 查询总线接口，用于分发查询到对应的处理器。
/// </summary>
public interface IQueryBus
{
    /// <summary>
    /// 异步发送查询进行处理。
    /// </summary>
    /// <typeparam name="TQuery">查询类型</typeparam>
    /// <typeparam name="TResult">查询结果类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>查询结果</returns>
    Task<TResult?> SendAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default) where TQuery : class;
}


