using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Models.Enums;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Core.Resilience.Services;

/// <summary>
/// 基于规则表的系统保护模式执行器。
/// </summary>
public sealed class RulesBasedSystemProtectionModeExecutor : ISystemProtectionModeExecutor
{
    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<RulesBasedSystemProtectionModeExecutor> _logger;

    /// <summary>
    /// 初始化基于规则表的系统保护模式执行器实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    public RulesBasedSystemProtectionModeExecutor(ILogger<RulesBasedSystemProtectionModeExecutor> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 评估当前请求在保护模式下的执行决策。
    /// </summary>
    /// <param name="context">保护模式执行上下文。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>保护模式执行决策。</returns>
    public Task<SystemProtectionExecutionDecision> EvaluateAsync(SystemProtectionExecutionContext context, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        bool allowed = IsAllowed(context.Snapshot.Mode, context.OperationKind);
        if (allowed)
        {
            return Task.FromResult(SystemProtectionExecutionDecision.Allow());
        }

        string reason = BuildReason(context.Snapshot.Mode, context.OperationKind);
        string errorCode = BuildErrorCode(context.Snapshot.Mode);
        _logger.LogDebug(
            "rules based protection executor evaluated request as blocked. request_type={RequestType}, mode={Mode}, operation_kind={OperationKind}, reason={Reason}",
            context.RequestType,
            context.Snapshot.Mode,
            context.OperationKind,
            reason);
        return Task.FromResult(SystemProtectionExecutionDecision.Block(reason, errorCode));
    }

    /// <summary>
    /// 判断当前模式是否允许指定操作类型。
    /// </summary>
    /// <param name="mode">系统保护模式。</param>
    /// <param name="operationKind">系统保护操作类型。</param>
    /// <returns>是否允许。</returns>
    private static bool IsAllowed(SystemProtectionMode mode, SystemProtectionOperationKind operationKind)
    {
        return mode switch
        {
            SystemProtectionMode.Normal => true,
            SystemProtectionMode.ReadOnlyDegraded => operationKind is SystemProtectionOperationKind.Read
                or SystemProtectionOperationKind.Recovery
                or SystemProtectionOperationKind.Control
                or SystemProtectionOperationKind.Authentication,
            SystemProtectionMode.Recovery => operationKind is SystemProtectionOperationKind.Recovery
                or SystemProtectionOperationKind.Control
                or SystemProtectionOperationKind.Authentication,
            SystemProtectionMode.EmergencyLocked => operationKind is SystemProtectionOperationKind.Recovery
                or SystemProtectionOperationKind.Control,
            SystemProtectionMode.Rollback => operationKind is SystemProtectionOperationKind.Read
                or SystemProtectionOperationKind.Control
                or SystemProtectionOperationKind.Authentication,
            _ => true
        };
    }

    /// <summary>
    /// 构建阻断原因。
    /// </summary>
    /// <param name="mode">系统保护模式。</param>
    /// <param name="operationKind">系统保护操作类型。</param>
    /// <returns>阻断原因。</returns>
    private static string BuildReason(SystemProtectionMode mode, SystemProtectionOperationKind operationKind)
    {
        return mode switch
        {
            SystemProtectionMode.ReadOnlyDegraded => $"只读降级模式下不允许 {operationKind} 操作。",
            SystemProtectionMode.Recovery => $"恢复模式下仅允许恢复、控制与认证操作，当前 {operationKind} 不允许执行。",
            SystemProtectionMode.EmergencyLocked => $"紧急锁定模式下仅允许恢复与控制操作，当前 {operationKind} 不允许执行。",
            SystemProtectionMode.Rollback => $"回滚模式下仅允许只读、控制与认证操作，当前 {operationKind} 不允许执行。",
            _ => $"当前保护模式 {mode} 不允许 {operationKind} 操作。"
        };
    }

    /// <summary>
    /// 构建阻断错误码。
    /// </summary>
    /// <param name="mode">系统保护模式。</param>
    /// <returns>错误码。</returns>
    private static string BuildErrorCode(SystemProtectionMode mode)
    {
        return mode switch
        {
            SystemProtectionMode.ReadOnlyDegraded => "SYSTEM_READ_ONLY_DEGRADED",
            SystemProtectionMode.Recovery => "SYSTEM_RECOVERY_MODE",
            SystemProtectionMode.EmergencyLocked => "SYSTEM_EMERGENCY_LOCKED",
            SystemProtectionMode.Rollback => "SYSTEM_ROLLBACK_MODE",
            _ => "BUSINESS_RULE_VIOLATION"
        };
    }
}
