using Insight.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Insight.Application.Behaviors
{
    /// <summary>
    /// 硬件保护行为，基于硬件指纹进行安全检查。
    /// </summary>
    /// <typeparam name="TRequest">请求类型</typeparam>
    /// <typeparam name="TResponse">响应类型</typeparam>
    public class HardwareGuardBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    {
        /// <summary>
        /// 日志记录器，用于输出硬件保护行为日志。
        /// </summary>
        private readonly ILogger<HardwareGuardBehavior<TRequest, TResponse>> _logger;

        /// <summary>
        /// 初始化硬件保护行为实例。
        /// </summary>
        /// <param name="logger">日志记录器</param>
        public HardwareGuardBehavior(ILogger<HardwareGuardBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// 异步处理请求或调用下一个处理程序，检查硬件指纹。
        /// </summary>
        /// <param name="request">请求对象</param>
        /// <param name="next">下一个处理程序的委托</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的响应结果</returns>
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            _logger.LogDebug("HardwareGuardBehavior running for {RequestType}", typeof(TRequest).Name);
            if (request is IHardwareGuardedRequest hardwareGuardedRequest && hardwareGuardedRequest.RequireHardwareValidation)
            {
                string fingerprint = hardwareGuardedRequest.HardwareFingerprint?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(fingerprint))
                {
                    throw new Exceptions.ApplicationException("硬件指纹不能为空。", "HARDWARE_FINGERPRINT_REQUIRED");
                }

                if (fingerprint.Length < 8 || fingerprint.Length > 128)
                {
                    throw new Exceptions.ApplicationException("硬件指纹格式无效。", "HARDWARE_FINGERPRINT_INVALID");
                }

                bool hasInvalidChar = fingerprint.Any(ch =>
                    !char.IsLetterOrDigit(ch) &&
                    ch != '-' &&
                    ch != '_' &&
                    ch != ':');

                if (hasInvalidChar)
                {
                    throw new Exceptions.ApplicationException("硬件指纹格式无效。", "HARDWARE_FINGERPRINT_INVALID");
                }
            }

            return await next();
        }
    }
}
