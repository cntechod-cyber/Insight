using Microsoft.AspNetCore.Http;

namespace Insight.Web.Services;

/// <summary>
/// 客户端 IP 解析器。
/// </summary>
internal static class ClientIpResolver
{
    /// <summary>
    /// 从请求上下文解析客户端 IP。
    /// </summary>
    /// <param name="context">HTTP 上下文。</param>
    /// <returns>客户端 IP 字符串。</returns>
    internal static string? Resolve(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue("X-Forwarded-For", out var forwardedFor))
        {
            string[] items = forwardedFor.ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (items.Length > 0 && !string.IsNullOrWhiteSpace(items[0]))
            {
                return items[0];
            }
        }

        if (context.Request.Headers.TryGetValue("X-Real-IP", out var realIp))
        {
            string value = realIp.ToString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return context.Connection.RemoteIpAddress?.ToString();
    }
}
