using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Web.Core.Observability.Interfaces;
using Insight.Web.Core.Observability.Models;
using Insight.Web.Services.Context;

namespace Insight.Web.Core.Observability;

/// <summary>
/// 入侵检测请求观测中间件。
/// </summary>
public sealed class IntrusionDetectionTelemetryMiddleware
{
    /// <summary>
    /// 下一个请求委托。
    /// </summary>
    private readonly RequestDelegate _next;

    /// <summary>
    /// 请求观测存储接口。
    /// </summary>
    private readonly IRequestObservationStore _requestObservationStore;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化入侵检测请求观测中间件实例。
    /// </summary>
    /// <param name="next">下一个请求委托。</param>
    /// <param name="requestObservationStore">请求观测存储接口。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public IntrusionDetectionTelemetryMiddleware(RequestDelegate next, IRequestObservationStore requestObservationStore, ITimeProvider? timeProvider = null)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _requestObservationStore = requestObservationStore ?? throw new ArgumentNullException(nameof(requestObservationStore));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 执行请求观测逻辑。
    /// </summary>
    /// <param name="context">HTTP 上下文。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        try
        {
            await _next(context);
        }
        finally
        {
            string clientIp = ClientIpResolver.Resolve(context) ?? "unknown";
            string path = context.Request.Path.HasValue ? context.Request.Path.Value! : "/";
            string method = context.Request.Method;
            int statusCode = context.Response.StatusCode;
            string userAgent = context.Request.Headers.UserAgent.ToString();
            _requestObservationStore.Record(new RequestObservation(clientIp, path, method, statusCode, userAgent, _timeProvider.UtcNow));
        }
    }
}
