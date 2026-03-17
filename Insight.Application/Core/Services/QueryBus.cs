using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ApplicationException = Insight.Application.Core.Exceptions.ApplicationException;

namespace Insight.Application.Core.Services;

/// <summary>
/// 查询总线实现，统一查询分发入口。
/// </summary>
public class QueryBus : IQueryBus
{
    /// <summary>
    /// 服务提供器，用于解析查询处理器。
    /// </summary>
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// 管道调度器，用于串联执行行为链。
    /// </summary>
    private readonly IPipelineDispatcher? _pipelineDispatcher;

    /// <summary>
    /// 运行时组件健康注册表。
    /// </summary>
    private readonly IRuntimeComponentHealthRegistry? _runtimeComponentHealthRegistry;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 已处理查询总数。
    /// </summary>
    private long _completedQueries;

    /// <summary>
    /// 初始化查询总线实例。
    /// </summary>
    /// <param name="serviceProvider">服务提供器。</param>
    /// <param name="pipelineDispatcher">管道调度器。</param>
    /// <param name="runtimeComponentHealthRegistry">运行时组件健康注册表。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public QueryBus(IServiceProvider serviceProvider, IPipelineDispatcher? pipelineDispatcher = null, IRuntimeComponentHealthRegistry? runtimeComponentHealthRegistry = null, ITimeProvider? timeProvider = null)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _pipelineDispatcher = pipelineDispatcher;
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 异步发送查询并返回查询结果。
    /// </summary>
    /// <typeparam name="TQuery">查询类型。</typeparam>
    /// <typeparam name="TResult">结果类型。</typeparam>
    /// <param name="query">查询对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    public async Task<TResult?> SendAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default) where TQuery : class
    {
        if (query == null)
        {
            throw new ArgumentNullException(nameof(query));
        }

        DateTime startedAtUtc = _timeProvider.UtcNow;
        _runtimeComponentHealthRegistry?.ReportHeartbeat("QueryBus", RuntimeComponentType.BusPipeline, startedAtUtc, typeof(TQuery).Name);
        IQueryHandler<TQuery, TResult> handler = _serviceProvider.GetRequiredService<IQueryHandler<TQuery, TResult>>();
        try
        {
            Insight.Shared.Results.Interfaces.IResult<TResult>? result = _pipelineDispatcher == null
                ? await handler.HandleAsync(query, cancellationToken)
                : await _pipelineDispatcher.DispatchAsync<TQuery, Insight.Shared.Results.Interfaces.IResult<TResult>>(
                    query,
                    ct => handler.HandleAsync(query, ct),
                    cancellationToken);
            ReportProgress(typeof(TQuery), startedAtUtc);
            if (result == null)
            {
                return default;
            }

            if (!result.IsSuccess)
            {
                throw new ApplicationException(result.ErrorMessage ?? "Query failed.", result.ErrorCode ?? "QUERY_FAILED");
            }

            return result.Value;
        }
        catch (Exception ex)
        {
            _runtimeComponentHealthRegistry?.ReportFailure("QueryBus", RuntimeComponentType.BusPipeline, _timeProvider.UtcNow, ex.Message);
            throw;
        }
    }

    /// <summary>
    /// 上报查询总线进度和模块健康信息。
    /// </summary>
    /// <param name="requestType">请求类型。</param>
    /// <param name="startedAtUtc">开始时间。</param>
    private void ReportProgress(Type requestType, DateTime startedAtUtc)
    {
        long progressValue = Interlocked.Increment(ref _completedQueries);
        double latencyMs = (_timeProvider.UtcNow - startedAtUtc).TotalMilliseconds;
        _runtimeComponentHealthRegistry?.ReportProgress("QueryBus", RuntimeComponentType.BusPipeline, progressValue, _timeProvider.UtcNow, null, latencyMs, requestType.Name);
        string moduleName = ResolveModuleName(requestType);
        if (!string.IsNullOrWhiteSpace(moduleName))
        {
            _runtimeComponentHealthRegistry?.ReportProgress($"Module:{moduleName}", RuntimeComponentType.Module, progressValue, _timeProvider.UtcNow, null, latencyMs, requestType.Name);
        }
    }

    /// <summary>
    /// 解析模块名称。
    /// </summary>
    /// <param name="requestType">请求类型。</param>
    /// <returns>模块名称。</returns>
    private static string ResolveModuleName(Type requestType)
    {
        string? fullName = requestType.FullName;
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return string.Empty;
        }

        string marker = ".Modules.";
        int markerIndex = fullName.IndexOf(marker, StringComparison.Ordinal);
        if (markerIndex < 0)
        {
            return string.Empty;
        }

        string remaining = fullName[(markerIndex + marker.Length)..];
        int separatorIndex = remaining.IndexOf('.');
        return separatorIndex > 0 ? remaining[..separatorIndex] : remaining;
    }
}
