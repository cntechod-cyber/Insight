using Microsoft.AspNetCore.Builder;
using Insight.Web.Middleware;

namespace Insight.Web.Extensions
{
    /// <summary>
    /// 中间件扩展方法类
    /// </summary>
    public static class MiddlewareExtensions
    {
        /// <summary>
        /// 使用全局异常处理中间件
        /// </summary>
        /// <param name="app">应用程序构建器</param>
        /// <returns>应用程序构建器实例</returns>
        public static IApplicationBuilder UseGlobalExceptionMiddleware(this IApplicationBuilder app) => app.UseMiddleware<GlobalExceptionMiddleware>();
    }
}
