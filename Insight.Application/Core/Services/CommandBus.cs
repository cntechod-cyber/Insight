using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Insight.Application.Core.Services;

/// <summary>
/// 命令总线实现，统一命令分发入口。
/// </summary>
public class CommandBus : ICommandBus
{
    /// <summary>
    /// 服务提供器，用于解析命令处理器。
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
    /// 已处理命令总数。
    /// </summary>
    private long _completedCommands;

    /// <summary>
    /// 初始化命令总线实例。
    /// </summary>
    /// <param name="serviceProvider">服务提供器。</param>
    /// <param name="pipelineDispatcher">管道调度器。</param>
    /// <param name="runtimeComponentHealthRegistry">运行时组件健康注册表。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public CommandBus(IServiceProvider serviceProvider, IPipelineDispatcher? pipelineDispatcher = null, IRuntimeComponentHealthRegistry? runtimeComponentHealthRegistry = null, ITimeProvider? timeProvider = null)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _pipelineDispatcher = pipelineDispatcher;
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 异步发送命令并返回处理结果。
    /// </summary>
    /// <typeparam name="TCommand">命令类型。</typeparam>
    /// <typeparam name="TResult">结果类型。</typeparam>
    /// <param name="command">命令对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>处理结果。</returns>
    public async Task<IResult<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default) where TCommand : class
    {
        if (command == null)
        {
            throw new ArgumentNullException(nameof(command));
        }

        DateTime startedAtUtc = _timeProvider.UtcNow;
        _runtimeComponentHealthRegistry?.ReportHeartbeat("CommandBus", RuntimeComponentType.BusPipeline, startedAtUtc, typeof(TCommand).Name);
        ICommandHandler<TCommand, TResult> handler = _serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResult>>();
        try
        {
            IResult<TResult> result = _pipelineDispatcher == null
                ? await handler.HandleAsync(command, cancellationToken)
                : await _pipelineDispatcher.DispatchAsync<TCommand, IResult<TResult>>(
                    command,
                    ct => handler.HandleAsync(command, ct),
                    cancellationToken);
            ReportProgress(typeof(TCommand), startedAtUtc);
            return result;
        }
        catch (Exception ex)
        {
            _runtimeComponentHealthRegistry?.ReportFailure("CommandBus", RuntimeComponentType.BusPipeline, _timeProvider.UtcNow, ex.Message);
            throw;
        }
    }

    /// <summary>
    /// 异步发送无返回值命令。
    /// </summary>
    /// <typeparam name="TCommand">命令类型。</typeparam>
    /// <param name="command">命令对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default) where TCommand : class
    {
        if (command == null)
        {
            throw new ArgumentNullException(nameof(command));
        }

        DateTime startedAtUtc = _timeProvider.UtcNow;
        _runtimeComponentHealthRegistry?.ReportHeartbeat("CommandBus", RuntimeComponentType.BusPipeline, startedAtUtc, typeof(TCommand).Name);
        ICommandHandlerVoid<TCommand> handler = _serviceProvider.GetRequiredService<ICommandHandlerVoid<TCommand>>();
        try
        {
            if (_pipelineDispatcher == null)
            {
                await handler.HandleAsync(command, cancellationToken);
            }
            else
            {
                await _pipelineDispatcher.DispatchAsync<TCommand, Insight.Shared.Results.Interfaces.IResult>(
                    command,
                    ct => handler.HandleAsync(command, ct),
                    cancellationToken);
            }

            ReportProgress(typeof(TCommand), startedAtUtc);
        }
        catch (Exception ex)
        {
            _runtimeComponentHealthRegistry?.ReportFailure("CommandBus", RuntimeComponentType.BusPipeline, _timeProvider.UtcNow, ex.Message);
            throw;
        }
    }

    /// <summary>
    /// 上报命令总线进度和模块健康信息。
    /// </summary>
    /// <param name="requestType">请求类型。</param>
    /// <param name="startedAtUtc">开始时间。</param>
    private void ReportProgress(Type requestType, DateTime startedAtUtc)
    {
        long progressValue = Interlocked.Increment(ref _completedCommands);
        double latencyMs = (_timeProvider.UtcNow - startedAtUtc).TotalMilliseconds;
        _runtimeComponentHealthRegistry?.ReportProgress("CommandBus", RuntimeComponentType.BusPipeline, progressValue, _timeProvider.UtcNow, null, latencyMs, requestType.Name);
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
