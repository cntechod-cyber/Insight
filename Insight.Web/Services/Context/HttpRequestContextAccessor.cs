using Insight.Application.Core.Interfaces;

namespace Insight.Web.Services.Context;

/// <summary>
/// HTTP 请求上下文访问器实现。
/// </summary>
public class HttpRequestContextAccessor : IRequestContextAccessor
{
    /// <summary>
    /// HTTP 上下文访问器。
    /// </summary>
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// 初始化 HTTP 请求上下文访问器实例。
    /// </summary>
    /// <param name="httpContextAccessor">HTTP 上下文访问器</param>
    public HttpRequestContextAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
    }

    /// <summary>
    /// 当前请求是否已认证。
    /// </summary>
    public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;

    /// <summary>
    /// 当前请求的用户标识。
    /// </summary>
    public string? UserId
    {
        get
        {
            HttpContext? context = _httpContextAccessor.HttpContext;
            if (context == null)
            {
                return null;
            }

            string? userIdFromClaim = context.User?.FindFirst("sub")?.Value ??
                context.User?.FindFirst("user_id")?.Value;
            if (!string.IsNullOrWhiteSpace(userIdFromClaim))
            {
                return userIdFromClaim;
            }

            return context.Request.Headers.TryGetValue("X-User-Id", out var value)
                ? value.ToString()
                : null;
        }
    }

    /// <summary>
    /// 当前请求的角色集合。
    /// </summary>
    public IReadOnlyCollection<string> Roles
    {
        get
        {
            HttpContext? context = _httpContextAccessor.HttpContext;
            if (context == null)
            {
                return Array.Empty<string>();
            }

            IEnumerable<string> claimRoles = context.User?.Claims
                .Where(c => string.Equals(c.Type, "role", StringComparison.OrdinalIgnoreCase))
                .Select(c => c.Value) ?? Array.Empty<string>();
            if (claimRoles.Any())
            {
                return claimRoles
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }

            if (!context.Request.Headers.TryGetValue("X-User-Roles", out var header))
            {
                return Array.Empty<string>();
            }

            return header.ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(role => !string.IsNullOrWhiteSpace(role))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
    }

    /// <summary>
    /// 当前请求的权限会话版本。
    /// </summary>
    public string? SessionPermissionVersion
    {
        get
        {
            HttpContext? context = _httpContextAccessor.HttpContext;
            if (context == null)
            {
                return null;
            }

            string? versionFromClaim = context.User?.FindFirst("permission_version")?.Value;
            if (!string.IsNullOrWhiteSpace(versionFromClaim))
            {
                return versionFromClaim;
            }

            return context.Request.Headers.TryGetValue("X-Permission-Version", out var value)
                ? value.ToString()
                : null;
        }
    }

    /// <summary>
    /// 当前请求的追踪标识。
    /// </summary>
    public string TraceId => _httpContextAccessor.HttpContext?.TraceIdentifier ?? string.Empty;
}


