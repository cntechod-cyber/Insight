using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Insight.Application.Interfaces;

namespace Insight.Application.Behaviors
{
    /// <summary>
    /// 数据验证行为，验证请求数据的有效性。
    /// </summary>
    /// <typeparam name="TRequest">请求类型</typeparam>
    /// <typeparam name="TResponse">响应类型</typeparam>
    public class DataValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    {
        /// <summary>
        /// 日志记录器，用于输出数据验证行为日志。
        /// </summary>
        private readonly ILogger<DataValidationBehavior<TRequest, TResponse>> _logger;

        /// <summary>
        /// 初始化数据验证行为实例。
        /// </summary>
        /// <param name="logger">日志记录器</param>
        public DataValidationBehavior(ILogger<DataValidationBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// 异步处理请求或调用下一个处理程序，验证请求数据。
        /// </summary>
        /// <param name="request">请求对象</param>
        /// <param name="next">下一个处理程序的委托</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的响应结果</returns>
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            _logger.LogDebug("DataValidationBehavior running for {RequestType}", typeof(TRequest).Name);
            // TODO: run validators; if invalid throw ValidationException
            return await next();
        }
    }
}
