namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 管道调度器接口，负责按注册顺序执行请求处理管道。
/// </summary>
public interface IPipelineDispatcher
{
    /// <summary>
    /// 异步分发请求并执行完整管道。
    /// </summary>
    /// <typeparam name="TRequest">请求类型</typeparam>
    /// <typeparam name="TResponse">响应类型</typeparam>
    /// <param name="request">请求对象</param>
    /// <param name="handler">最终处理器委托</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>处理结果</returns>
    Task<TResponse> DispatchAsync<TRequest, TResponse>(TRequest request, Func<CancellationToken, Task<TResponse>> handler, CancellationToken cancellationToken = default) where TRequest : class;
}


