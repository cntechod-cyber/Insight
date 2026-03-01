using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Insight.Web.Models;

namespace Insight.Web.Middleware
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
                context.Response.StatusCode = 500;
                context.Response.ContentType = "application/json";
                var response = new ErrorResponse("An unexpected error occurred.", ex.Message);
                var result = JsonSerializer.Serialize(response);
                await context.Response.WriteAsync(result);
            }
        }
    }
}
