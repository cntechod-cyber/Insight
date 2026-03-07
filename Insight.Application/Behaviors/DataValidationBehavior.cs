using Insight.Application.Interfaces;
using Insight.Application.Validation.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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
        /// 服务提供器，用于解析请求对应的验证器。
        /// </summary>
        private readonly IServiceProvider? _serviceProvider;

        /// <summary>
        /// 初始化数据验证行为实例。
        /// </summary>
        /// <param name="logger">日志记录器</param>
        public DataValidationBehavior(ILogger<DataValidationBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// 初始化数据验证行为实例。
        /// </summary>
        /// <param name="logger">日志记录器</param>
        /// <param name="serviceProvider">服务提供器</param>
        public DataValidationBehavior(ILogger<DataValidationBehavior<TRequest, TResponse>> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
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
            if (_serviceProvider != null)
            {
                Type validatorType = typeof(IValidator<>).MakeGenericType(typeof(TRequest));
                IEnumerable<object?> validators = _serviceProvider.GetServices(validatorType);
                List<string> errors = new();

                foreach (object? validator in validators)
                {
                    if (validator is IValidator<TRequest> typedValidator)
                    {
                        IValidationResult validationResult = await typedValidator.ValidateAsync(request, cancellationToken);
                        if (!validationResult.IsValid)
                        {
                            errors.AddRange(validationResult.GetErrorMessages());
                        }
                    }
                }

                if (errors.Count > 0)
                {
                    throw new Exceptions.ValidationException("请求数据验证失败。", errors);
                }
            }

            return await next();
        }
    }
}
