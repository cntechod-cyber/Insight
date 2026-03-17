using Insight.Application.Core.Enums;
using Insight.Application.Core.Exceptions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Messaging.Commands;
using Insight.Application.Core.Messaging.Queries;
using Microsoft.Extensions.Logging;

namespace Insight.Application.Core.Behaviors;

/// <summary>
/// 模块保护行为，用于在总线中执行模块级保护决策。
/// </summary>
/// <typeparam name="TRequest">请求类型。</typeparam>
/// <typeparam name="TResponse">响应类型。</typeparam>
public class ModuleProtectionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<ModuleProtectionBehavior<TRequest, TResponse>> _logger;

    /// <summary>
    /// 模块保护状态存储接口。
    /// </summary>
    private readonly IModuleProtectionStateStore? _moduleProtectionStateStore;

    /// <summary>
    /// 初始化模块保护行为实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    public ModuleProtectionBehavior(ILogger<ModuleProtectionBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 初始化模块保护行为实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="moduleProtectionStateStore">模块保护状态存储接口。</param>
    public ModuleProtectionBehavior(ILogger<ModuleProtectionBehavior<TRequest, TResponse>> logger, IModuleProtectionStateStore moduleProtectionStateStore)
    {
        _logger = logger;
        _moduleProtectionStateStore = moduleProtectionStateStore;
    }

    /// <summary>
    /// 异步处理请求。
    /// </summary>
    /// <param name="request">请求对象。</param>
    /// <param name="next">下一个处理程序委托。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>响应结果。</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        _logger.LogDebug("ModuleProtectionBehavior running for {RequestType}", typeof(TRequest).Name);
        if (_moduleProtectionStateStore == null)
        {
            return await next();
        }

        string moduleName = ResolveModuleName(request);
        if (string.IsNullOrWhiteSpace(moduleName))
        {
            return await next();
        }

        ModuleProtectionStateSnapshot snapshot = _moduleProtectionStateStore.GetCurrent(moduleName);
        if (snapshot.Mode == ModuleProtectionMode.Normal)
        {
            return await next();
        }

        SystemProtectionOperationKind operationKind = ResolveOperationKind(request);
        if (ShouldBlock(snapshot.Mode, operationKind))
        {
            _logger.LogWarning(
                "ModuleProtectionBehavior blocked request {RequestType}, Module={ModuleName}, Mode={Mode}, OperationKind={OperationKind}, Reason={Reason}.",
                typeof(TRequest).Name,
                moduleName,
                snapshot.Mode,
                operationKind,
                snapshot.Reason);
            throw new Insight.Application.Core.Exceptions.ApplicationException(
                $"模块 {moduleName} 当前处于保护模式，暂不允许该操作。",
                "MODULE_PROTECTION_BLOCKED");
        }

        return await next();
    }

    /// <summary>
    /// 判断是否应阻断。
    /// </summary>
    /// <param name="mode">模块保护模式。</param>
    /// <param name="operationKind">操作类型。</param>
    /// <returns>是否应阻断。</returns>
    private static bool ShouldBlock(ModuleProtectionMode mode, SystemProtectionOperationKind operationKind)
    {
        return mode switch
        {
            ModuleProtectionMode.ReadOnlyDegraded => operationKind == SystemProtectionOperationKind.Write,
            ModuleProtectionMode.Recovery => operationKind != SystemProtectionOperationKind.Recovery && operationKind != SystemProtectionOperationKind.Control,
            ModuleProtectionMode.Suspended => operationKind != SystemProtectionOperationKind.Control,
            _ => false
        };
    }

    /// <summary>
    /// 解析模块名称。
    /// </summary>
    /// <param name="request">请求对象。</param>
    /// <returns>模块名称。</returns>
    private static string ResolveModuleName(TRequest request)
    {
        if (request is IModuleProtectionAwareRequest moduleAwareRequest)
        {
            return moduleAwareRequest.ModuleName;
        }

        string? fullName = typeof(TRequest).FullName;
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

    /// <summary>
    /// 解析操作类型。
    /// </summary>
    /// <param name="request">请求对象。</param>
    /// <returns>操作类型。</returns>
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
