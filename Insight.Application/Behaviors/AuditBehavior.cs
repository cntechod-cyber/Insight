using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Insight.Application.Interfaces;

namespace Insight.Application.Behaviors
{
    /// <summary>
    /// 审计行为，记录请求处理的相关审计信息。
    /// </summary>
    /// <typeparam name="TRequest">请求类型</typeparam>
    /// <typeparam name="TResponse">响应类型</typeparam>
    public class AuditBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    {
        /// <summary>
        /// 日志记录器，用于输出审计行为日志。
        /// </summary>
        private readonly ILogger<AuditBehavior<TRequest, TResponse>> _logger;

        /// <summary>
        /// 初始化审计行为实例。
        /// </summary>
        /// <param name="logger">日志记录器</param>
        public AuditBehavior(ILogger<AuditBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// 异步处理请求或调用下一个处理程序，记录审计信息。
        /// </summary>
        /// <param name="request">请求对象</param>
        /// <param name="next">下一个处理程序的委托</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的响应结果</returns>
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            _logger.LogDebug("AuditBehavior running for {RequestType}", typeof(TRequest).Name);
            // TODO: persist audit/outbox entry before/after handler
            return await next();
        }
    }
}
