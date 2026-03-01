using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Insight.Application.Interfaces;

namespace Insight.Application.Behaviors
{
    /// <summary>
    /// 限流行为，控制请求的处理频率防止系统过载。
    /// </summary>
    /// <typeparam name="TRequest">请求类型</typeparam>
    /// <typeparam name="TResponse">响应类型</typeparam>
    public class RateLimitBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    {
        /// <summary>
        /// 日志记录器，用于输出限流行为日志。
        /// </summary>
        private readonly ILogger<RateLimitBehavior<TRequest, TResponse>> _logger;

        /// <summary>
        /// 初始化限流行为实例。
        /// </summary>
        /// <param name="logger">日志记录器</param>
        public RateLimitBehavior(ILogger<RateLimitBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// 异步处理请求或调用下一个处理程序，检查请求频率限制。
        /// </summary>
        /// <param name="request">请求对象</param>
        /// <param name="next">下一个处理程序的委托</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的响应结果</returns>
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            _logger.LogDebug("RateLimitBehavior running for {RequestType}", typeof(TRequest).Name);
            // TODO: implement rate limiting logic
            return await next();
        }
    }
}
