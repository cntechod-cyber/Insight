using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Insight.Application.Interfaces;

namespace Insight.Application.Behaviors
{
    /// <summary>
    /// 幂等性行为，确保相同请求只会被处理一次。
    /// </summary>
    /// <typeparam name="TRequest">请求类型</typeparam>
    /// <typeparam name="TResponse">响应类型</typeparam>
    public class IdempotencyBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    {
        /// <summary>
        /// 日志记录器，用于输出幂等性检查行为日志。
        /// </summary>
        private readonly ILogger<IdempotencyBehavior<TRequest, TResponse>> _logger;

        /// <summary>
        /// 初始化幂等性行为实例。
        /// </summary>
        /// <param name="logger">日志记录器</param>
        public IdempotencyBehavior(ILogger<IdempotencyBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// 异步处理请求或调用下一个处理程序，检查幂等性键。
        /// </summary>
        /// <param name="request">请求对象</param>
        /// <param name="next">下一个处理程序的委托</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的响应结果</returns>
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            _logger.LogDebug("IdempotencyBehavior running for {RequestType}", typeof(TRequest).Name);
            // TODO: check idempotency keys and short-circuit if already processed
            return await next();
        }
    }
}
