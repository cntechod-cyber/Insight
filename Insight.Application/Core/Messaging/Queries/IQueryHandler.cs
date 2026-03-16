using Insight.Shared.Results.Interfaces;

namespace Insight.Application.Core.Messaging.Queries;

/// <summary>
/// 查询处理器接口，定义查询的处理规范。
/// </summary>
/// <typeparam name="TQuery">查询类型</typeparam>
/// <typeparam name="TResult">查询结果类型</typeparam>
public interface IQueryHandler<in TQuery, TResult> where TQuery : class
{
    /// <summary>
    /// 异步处理查询。
    /// </summary>
    /// <param name="query">查询对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>查询结果</returns>
    Task<IResult<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
}


