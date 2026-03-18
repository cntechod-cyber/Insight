using Insight.Application.Core.Services;
using Insight.Shared.Results.Models;
using Insight.Web.Core.Extensions;
using System.Text.Json;

namespace Insight.Web.Core.Middleware
{
    /// <summary>
    /// 全局异常处理中间件，捕获并处理所有未处理的异常。
    /// </summary>
    public class GlobalExceptionMiddleware
    {
        /// <summary>
        /// 请求管道中的下一个中间件。
        /// </summary>
        private readonly RequestDelegate _next;
        /// <summary>
        /// 日志记录器，用于输出异常日志。
        /// </summary>
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        /// <summary>
        /// 初始化全局异常处理中间件实例。
        /// </summary>
        /// <param name="next">请求管道中的下一个中间件</param>
        /// <param name="logger">日志记录器</param>
        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        /// <summary>
        /// 异步调用中间件，处理请求并捕获异常。
        /// </summary>
        /// <param name="context">HTTP 上下文</param>
        /// <returns>表示异步操作的任务</returns>
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception caught by GlobalExceptionMiddleware");
                if (context.Response.HasStarted)
                {
                    _logger.LogWarning("Response has already started, skip rewriting error response.");
                    throw;
                }

                var (statusCode, response) = MapException(ex, context.TraceIdentifier);
                context.Response.StatusCode = statusCode;
                context.Response.ContentType = "application/json";
                var result = JsonSerializer.Serialize(response);
                await context.Response.WriteAsync(result);
            }
        }

        /// <summary>
        /// 将异常映射为 HTTP 状态码和统一响应体。
        /// </summary>
        /// <param name="exception">异常对象</param>
        /// <param name="traceId">链路追踪标识</param>
        /// <returns>状态码与响应体</returns>
        private (int StatusCode, ApiResponse Response) MapException(Exception exception, string traceId)
        {
            if (exception is Insight.Application.Core.Exceptions.ValidationException validationException)
            {
                string message = SensitiveDataMasker.MaskText(validationException.Message, _logger) ?? string.Empty;
                IReadOnlyList<string>? errors = SensitiveDataMasker.MaskTextList(validationException.Errors, _logger);
                return (ErrorStatusCodeMapper.Map("VALIDATION_FAILED"), ApiResponseFactory.Failure(traceId, message, "VALIDATION_FAILED", errors));
            }

            if (exception is Insight.Application.Core.Exceptions.ApplicationException applicationException)
            {
                int statusCode = ErrorStatusCodeMapper.Map(applicationException.ErrorCode);

                string message = SensitiveDataMasker.MaskText(applicationException.Message, _logger) ?? string.Empty;
                return (statusCode, ApiResponseFactory.Failure(traceId, message, applicationException.ErrorCode));
            }

            return (ErrorStatusCodeMapper.Map("INTERNAL_ERROR"), ApiResponseFactory.Failure(traceId, "服务器内部错误，请联系管理员。", "INTERNAL_ERROR"));
        }
    }
}



