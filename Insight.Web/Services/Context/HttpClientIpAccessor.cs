using Microsoft.AspNetCore.Http;
using Insight.Application.Interfaces;

namespace Insight.Web.Services;

/// <summary>
/// 基于 HTTP 请求上下文读取客户端 IP 的访问器。
/// </summary>
public sealed class HttpClientIpAccessor : IClientIpAccessor
{
    /// <summary>
    /// HTTP 上下文访问器。
    /// </summary>
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// 初始化客户端 IP 访问器实例。
    /// </summary>
    /// <param name="httpContextAccessor">HTTP 上下文访问器。</param>
    public HttpClientIpAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
    }

    /// <summary>
    /// 当前请求的客户端 IP。
    /// </summary>
    public string? ClientIp
    {
        get
        {
            HttpContext? context = _httpContextAccessor.HttpContext;
            if (context == null)
            {
                return null;
            }

            return ClientIpResolver.Resolve(context);
        }
    }
}
