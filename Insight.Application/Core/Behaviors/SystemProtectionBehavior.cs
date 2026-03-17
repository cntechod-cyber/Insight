using Insight.Application.Core.Enums;
using Insight.Application.Core.Exceptions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Messaging.Commands;
using Insight.Application.Core.Messaging.Queries;
using Insight.Application.Core.Models;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Microsoft.Extensions.Logging;

namespace Insight.Application.Core.Behaviors;

/// <summary>
/// 系统保护行为，用于在总线中感知保护状态并执行保护模式决策。
/// </summary>
/// <typeparam name="TRequest">请求类型。</typeparam>
/// <typeparam name="TResponse">响应类型。</typeparam>
public class SystemProtectionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    /// <summary>
    /// 日志记录器，用于输出系统保护行为日志。
    /// </summary>
    private readonly ILogger<SystemProtectionBehavior<TRequest, TResponse>> _logger;

    /// <summary>
    /// 系统保护状态存储接口。
    /// </summary>
    private readonly ISystemProtectionStateStore? _stateStore;

    /// <summary>
    /// 系统保护模式执行器。
    /// </summary>
    private readonly ISystemProtectionModeExecutor? _modeExecutor;

    /// <summary>
    /// 初始化系统保护行为实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    public SystemProtectionBehavior(ILogger<SystemProtectionBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 初始化系统保护行为实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="stateStore">系统保护状态存储接口。</param>
    public SystemProtectionBehavior(ILogger<SystemProtectionBehavior<TRequest, TResponse>> logger, ISystemProtectionStateStore stateStore)
    {
        _logger = logger;
        _stateStore = stateStore;
    }

    /// <summary>
    /// 初始化系统保护行为实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="stateStore">系统保护状态存储接口。</param>
    /// <param name="modeExecutor">系统保护模式执行器。</param>
    public SystemProtectionBehavior(ILogger<SystemProtectionBehavior<TRequest, TResponse>> logger, ISystemProtectionStateStore stateStore, ISystemProtectionModeExecutor modeExecutor)
    {
        _logger = logger;
        _stateStore = stateStore;
        _modeExecutor = modeExecutor;
    }

    /// <summary>
    /// 异步处理请求或调用下一个处理程序，感知当前系统保护状态。
    /// </summary>
    /// <param name="request">请求对象。</param>
    /// <param name="next">下一个处理程序的委托。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的响应结果。</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        _logger.LogDebug("SystemProtectionBehavior running for {RequestType}", typeof(TRequest).Name);
        if (_stateStore == null)
        {
            return await next();
        }

        SystemProtectionExecutionContext context = BuildExecutionContext(request);
        if (_modeExecutor != null)
        {
            SystemProtectionExecutionDecision decision = await _modeExecutor.EvaluateAsync(context, cancellationToken);
            if (decision.ShouldBlock)
            {
                _logger.LogWarning(
                    "SystemProtectionBehavior blocked request {RequestType}, Mode={Mode}, OperationKind={OperationKind}, ErrorCode={ErrorCode}, Reason={Reason}.",
                    context.RequestType,
                    context.Snapshot.Mode,
                    context.OperationKind,
                    decision.ErrorCode,
                    decision.Reason);
                throw new global::Insight.Application.Core.Exceptions.ApplicationException(
                    string.IsNullOrWhiteSpace(decision.Reason) ? "当前系统保护模式不允许该操作。" : decision.Reason!,
                    string.IsNullOrWhiteSpace(decision.ErrorCode) ? "BUSINESS_RULE_VIOLATION" : decision.ErrorCode!);
            }
        }

        return await next();
    }

    /// <summary>
    /// 构建系统保护执行上下文。
    /// </summary>
    /// <param name="request">请求对象。</param>
    /// <returns>系统保护执行上下文。</returns>
    private SystemProtectionExecutionContext BuildExecutionContext(TRequest request)
    {
        return new SystemProtectionExecutionContext(
            typeof(TRequest).Name,
            ResolveRequestId(request),
            ResolveOperationKind(request),
            _stateStore!.GetCurrent());
    }

    /// <summary>
    /// 解析请求标识。
    /// </summary>
    /// <param name="request">请求对象。</param>
    /// <returns>请求标识。</returns>
    private static string ResolveRequestId(TRequest request)
    {
        return request switch
        {
            BaseCommand command => command.RequestId,
            BaseQuery query => query.RequestId,
            _ => string.Empty
        };
    }

    /// <summary>
    /// 解析系统保护操作类型。
    /// </summary>
    /// <param name="request">请求对象。</param>
    /// <returns>系统保护操作类型。</returns>
    private static SystemProtectionOperationKind ResolveOperationKind(TRequest request)
    {
        if (request is ISystemProtectionAwareRequest awareRequest)
        {
            return awareRequest.ProtectionOperationKind;
        }

        return request switch
        {
            BaseQuery => SystemProtectionOperationKind.Read,
            BaseCommand => SystemProtectionOperationKind.Write,
            _ => SystemProtectionOperationKind.Unknown
        };
    }
}
