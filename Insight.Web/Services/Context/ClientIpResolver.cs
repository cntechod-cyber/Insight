namespace Insight.Web.Services.Context;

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
        if (context == null)
        {
            return null;
        }

        // 为避免被伪造请求头绕过限流，默认仅信任连接层远端地址。
        return context.Connection.RemoteIpAddress?.ToString();
    }
}
