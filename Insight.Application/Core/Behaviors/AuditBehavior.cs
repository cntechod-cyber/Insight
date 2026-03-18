using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Services;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Insight.Application.Core.Behaviors;

/// <summary>
/// 审计行为，记录请求处理的相关审计信息。
/// </summary>
/// <typeparam name="TRequest">请求类型</typeparam>
/// <typeparam name="TResponse">响应类型</typeparam>
public class AuditBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    /// <summary>
    /// 日志记录器，用于输出审计行为日志。
    /// </summary>
    private readonly ILogger<AuditBehavior<TRequest, TResponse>> _logger;
    /// <summary>
    /// 审计 Outbox 写入器，用于写入审计事件。
    /// </summary>
    private readonly IAuditOutboxWriter? _outboxWriter;
    /// <summary>
    /// 请求上下文访问器，用于读取用户与追踪信息。
    /// </summary>
    private readonly IRequestContextAccessor? _requestContextAccessor;

    /// <summary>
    /// 时间提供器，用于生成审计时间戳。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化审计行为实例。
    /// </summary>
    /// <param name="logger">日志记录器</param>
    /// <param name="outboxWriter">审计 Outbox 写入器</param>
    /// <param name="requestContextAccessor">请求上下文访问器</param>
    public AuditBehavior(ILogger<AuditBehavior<TRequest, TResponse>> logger, IAuditOutboxWriter? outboxWriter = null, IRequestContextAccessor? requestContextAccessor = null, ITimeProvider? timeProvider = null)
    {
        _logger = logger;
        _outboxWriter = outboxWriter;
        _requestContextAccessor = requestContextAccessor;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 异步处理请求或调用下一个处理程序，记录审计信息。
    /// </summary>
    /// <param name="request">请求对象</param>
    /// <param name="next">下一个处理程序的委托</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的响应结果</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        _logger.LogDebug("AuditBehavior running for {RequestType}", typeof(TRequest).Name);
        try
        {
            TResponse response = await next();
            await WriteSuccessOutboxAsync(request, response, cancellationToken);
            return response;
        }
        catch (Exception ex)
        {
            try
            {
                await WriteFailureOutboxAsync(request, ex.Message, cancellationToken);
            }
            catch (Exception outboxException)
            {
                _logger.LogError(
                    outboxException,
                    "AuditBehavior failed to write failure outbox for {RequestType}.",
                    typeof(TRequest).Name);
            }

            throw;
        }
    }

    private Task WriteSuccessOutboxAsync(TRequest request, TResponse response, CancellationToken cancellationToken)
    {
        return WriteOutboxAsync(request, response, true, null, cancellationToken);
    }

    private Task WriteFailureOutboxAsync(TRequest request, string? errorMessage, CancellationToken cancellationToken)
    {
        return WriteOutboxAsync(request, null, false, errorMessage, cancellationToken);
    }

    private async Task WriteOutboxAsync(TRequest request, object? response, bool isSuccess, string? errorMessage, CancellationToken cancellationToken)
    {
        if (_outboxWriter == null)
        {
            return;
        }

        string eventType = $"{typeof(TRequest).Name}.{(isSuccess ? "Succeeded" : "Failed")}";
        object? maskedRequest = SensitiveDataMasker.MaskObject(request, _logger);
        object? maskedResponse = isSuccess ? SensitiveDataMasker.MaskObject(response, _logger) : null;
        string? maskedError = SensitiveDataMasker.MaskText(errorMessage, _logger);
        string payload = JsonSerializer.Serialize(new
        {
            RequestType = typeof(TRequest).FullName,
            Request = maskedRequest,
            ResponseType = isSuccess ? typeof(TResponse).FullName : null,
            Response = maskedResponse,
            Success = isSuccess,
            Error = maskedError,
            UserId = _requestContextAccessor?.UserId,
            TraceId = _requestContextAccessor?.TraceId,
            OccurredAtUtc = _timeProvider.UtcNow
        });

        await _outboxWriter.WriteAsync(eventType, payload, cancellationToken);
    }
}


