using Insight.Shared.Results.Models;
using Insight.Web.Core.Observability;
using System.Text.RegularExpressions;

namespace Insight.Web.Core.Middleware;

/// <summary>
/// API 版本治理中间件，处理版本协商、范围校验与弃用头输出。
/// </summary>
public sealed class ApiVersioningMiddleware
{
    /// <summary>
    /// 版本路由段匹配表达式。
    /// </summary>
    private static readonly Regex RouteVersionRegex = new(@"/api/v(?<version>\d+(\.\d+)?)(/|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// 请求管道中的下一个中间件。
    /// </summary>
    private readonly RequestDelegate _next;

    /// <summary>
    /// API 版本治理配置项。
    /// </summary>
    private readonly ApiVersioningOptions _options;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<ApiVersioningMiddleware> _logger;

    /// <summary>
    /// 初始化 API 版本治理中间件实例。
    /// </summary>
    /// <param name="next">请求管道中的下一个中间件。</param>
    /// <param name="options">版本治理配置项。</param>
    /// <param name="logger">日志记录器。</param>
    public ApiVersioningMiddleware(RequestDelegate next, ApiVersioningOptions options, ILogger<ApiVersioningMiddleware> logger)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 执行 API 版本治理。
    /// </summary>
    /// <param name="context">HTTP 上下文。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        SetVersionHeaders(context.Response);

        string? queryVersionRaw = ResolveVersionFromQuery(context);
        string? headerVersionRaw = ResolveVersionFromHeader(context);
        string queryVersion = NormalizeVersion(queryVersionRaw);
        string headerVersion = NormalizeVersion(headerVersionRaw);
        if (!string.IsNullOrWhiteSpace(queryVersion) &&
            !string.IsNullOrWhiteSpace(headerVersion) &&
            !string.Equals(queryVersion, headerVersion, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("API version conflict. QueryVersion={QueryVersion}, HeaderVersion={HeaderVersion}", queryVersion, headerVersion);
            await WriteVersionErrorAsync(context, "API_VERSION_CONFLICT", "请求头版本与查询参数版本不一致。");
            return;
        }

        string? requestedVersionRaw = ResolveRequestedVersion(queryVersionRaw, headerVersionRaw, context);
        string requestedVersion = NormalizeVersion(requestedVersionRaw);
        if (string.IsNullOrWhiteSpace(requestedVersion))
        {
            requestedVersion = NormalizeVersion(_options.DefaultVersion);
        }

        string? routeVersion = ResolveRouteVersion(context.Request.Path.Value);
        if (!string.IsNullOrWhiteSpace(routeVersion) &&
            !string.Equals(routeVersion, requestedVersion, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("API version mismatch. RouteVersion={RouteVersion}, RequestedVersion={RequestedVersion}", routeVersion, requestedVersion);
            await WriteVersionErrorAsync(context, "API_VERSION_MISMATCH", "请求版本与路由版本不一致。");
            return;
        }

        string[] supportedVersions = _options.SupportedVersions
            .Select(NormalizeVersion)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (!supportedVersions.Contains(requestedVersion, StringComparer.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Unsupported API version. RequestedVersion={RequestedVersion}", requestedVersion);
            await WriteVersionErrorAsync(context, "API_VERSION_UNSUPPORTED", "请求的 API 版本不受支持。");
            return;
        }

        context.Items["api-version"] = requestedVersion;
        context.Response.Headers["api-selected-version"] = requestedVersion;

        string[] deprecatedVersions = _options.DeprecatedVersions
            .Select(NormalizeVersion)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (deprecatedVersions.Contains(requestedVersion, StringComparer.OrdinalIgnoreCase))
        {
            context.Response.Headers["Deprecation"] = "true";
            if (!string.IsNullOrWhiteSpace(_options.SunsetUtc))
            {
                context.Response.Headers["Sunset"] = _options.SunsetUtc;
            }
        }

        await _next(context);
    }

    /// <summary>
    /// 输出版本支持相关响应头。
    /// </summary>
    /// <param name="response">HTTP 响应对象。</param>
    private void SetVersionHeaders(HttpResponse response)
    {
        string[] supportedVersions = _options.SupportedVersions
            .Select(NormalizeVersion)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        string[] deprecatedVersions = _options.DeprecatedVersions
            .Select(NormalizeVersion)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        response.Headers["api-supported-versions"] = string.Join(", ", supportedVersions);
        if (deprecatedVersions.Length > 0)
        {
            response.Headers["api-deprecated-versions"] = string.Join(", ", deprecatedVersions);
        }
    }

    /// <summary>
    /// 解析请求中的版本号。
    /// </summary>
    /// <param name="context">HTTP 上下文。</param>
    /// <returns>原始版本值。</returns>
    private string? ResolveRequestedVersion(string? queryVersionRaw, string? headerVersionRaw, HttpContext context)
    {
        string normalizedQueryVersion = NormalizeVersion(queryVersionRaw);
        if (!string.IsNullOrWhiteSpace(normalizedQueryVersion))
        {
            return normalizedQueryVersion;
        }

        string normalizedHeaderVersion = NormalizeVersion(headerVersionRaw);
        if (!string.IsNullOrWhiteSpace(normalizedHeaderVersion))
        {
            return normalizedHeaderVersion;
        }

        string? routeVersion = ResolveRouteVersion(context.Request.Path.Value);
        return routeVersion;
    }

    private string? ResolveVersionFromQuery(HttpContext context)
    {
        if (!context.Request.Query.TryGetValue(_options.QueryParameterName, out var queryValue))
        {
            return null;
        }

        string candidate = queryValue.ToString().Trim();
        return string.IsNullOrWhiteSpace(candidate) ? null : candidate;
    }

    private string? ResolveVersionFromHeader(HttpContext context)
    {
        if (!context.Request.Headers.TryGetValue(_options.HeaderName, out var headerValue))
        {
            return null;
        }

        string candidate = headerValue.ToString().Trim();
        return string.IsNullOrWhiteSpace(candidate) ? null : candidate;
    }

    /// <summary>
    /// 从路由中解析版本号。
    /// </summary>
    /// <param name="path">请求路径。</param>
    /// <returns>解析后的版本号。</returns>
    private static string? ResolveRouteVersion(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        Match match = RouteVersionRegex.Match(path);
        if (!match.Success)
        {
            return null;
        }

        return NormalizeVersion(match.Groups["version"].Value);
    }

    /// <summary>
    /// 标准化版本号格式。
    /// </summary>
    /// <param name="version">原始版本号。</param>
    /// <returns>标准化后的版本号。</returns>
    private static string NormalizeVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            return string.Empty;
        }

        string candidate = version.Trim();
        if (candidate.StartsWith("v", StringComparison.OrdinalIgnoreCase))
        {
            candidate = candidate[1..];
        }

        if (!candidate.Contains('.', StringComparison.Ordinal))
        {
            candidate = $"{candidate}.0";
        }

        return candidate;
    }

    /// <summary>
    /// 输出版本错误响应。
    /// </summary>
    /// <param name="context">HTTP 上下文。</param>
    /// <param name="errorCode">错误码。</param>
    /// <param name="message">错误消息。</param>
    /// <returns>表示异步操作的任务。</returns>
    private static async Task WriteVersionErrorAsync(HttpContext context, string errorCode, string message)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        context.Response.ContentType = "application/json";
        ApiResponse response = ApiResponse.Fail(context.TraceIdentifier, message, errorCode);
        await context.Response.WriteAsJsonAsync(response);
    }
}



