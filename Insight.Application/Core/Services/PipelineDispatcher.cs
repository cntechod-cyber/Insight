using Insight.Application.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Insight.Application.Core.Services;

/// <summary>
/// 管道调度器实现，按顺序执行请求行为链。
/// </summary>
public class PipelineDispatcher : IPipelineDispatcher
{
    /// <summary>
    /// 服务提供器，用于解析行为链实例。
    /// </summary>
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// 初始化管道调度器实例。
    /// </summary>
    /// <param name="serviceProvider">服务提供器</param>
    public PipelineDispatcher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    /// <summary>
    /// 异步分发请求并执行完整管道。
    /// </summary>
    /// <typeparam name="TRequest">请求类型</typeparam>
    /// <typeparam name="TResponse">响应类型</typeparam>
    /// <param name="request">请求对象</param>
    /// <param name="handler">最终处理器委托</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>处理结果</returns>
    public async Task<TResponse> DispatchAsync<TRequest, TResponse>(TRequest request, Func<CancellationToken, Task<TResponse>> handler, CancellationToken cancellationToken = default) where TRequest : class
    {
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (handler == null)
        {
            throw new ArgumentNullException(nameof(handler));
        }

        IEnumerable<IPipelineBehavior<TRequest, TResponse>> behaviors = _serviceProvider.GetServices<IPipelineBehavior<TRequest, TResponse>>();
        RequestHandlerDelegate<TResponse> next = () => handler(cancellationToken);

        // Reverse the resolved sequence so the first registered behavior stays outermost.
        foreach (IPipelineBehavior<TRequest, TResponse> behavior in behaviors.Reverse())
        {
            RequestHandlerDelegate<TResponse> current = next;
            next = () => behavior.Handle(request, current, cancellationToken);
        }

        return await next();
    }
}



