using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Insight.Application.Interfaces;

namespace Insight.Application.Behaviors
{
    /// <summary>
    /// 认证行为，验证请求的用户身份。
    /// </summary>
    /// <typeparam name="TRequest">请求类型</typeparam>
    /// <typeparam name="TResponse">响应类型</typeparam>
    public class AuthenticationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    {
        /// <summary>
        /// 日志记录器，用于输出认证行为日志。
        /// </summary>
        private readonly ILogger<AuthenticationBehavior<TRequest, TResponse>> _logger;

        /// <summary>
        /// 初始化认证行为实例。
        /// </summary>
        /// <param name="logger">日志记录器</param>
        public AuthenticationBehavior(ILogger<AuthenticationBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// 异步处理请求或调用下一个处理程序，验证用户身份。
        /// </summary>
        /// <param name="request">请求对象</param>
        /// <param name="next">下一个处理程序的委托</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的响应结果</returns>
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            _logger.LogDebug("AuthenticationBehavior running for {RequestType}", typeof(TRequest).Name);
            // TODO: implement authentication checks
            return await next();
        }
    }
}
