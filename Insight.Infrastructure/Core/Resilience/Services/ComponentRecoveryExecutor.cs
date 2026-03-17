using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;

namespace Insight.Infrastructure.Core.Resilience.Services;

/// <summary>
/// 组件恢复执行器实现。
/// </summary>
public sealed class ComponentRecoveryExecutor : IComponentRecoveryExecutor
{
    /// <summary>
    /// 组件恢复注册表。
    /// </summary>
    private readonly IComponentRecoveryRegistry _componentRecoveryRegistry;

    /// <summary>
    /// 初始化组件恢复执行器实例。
    /// </summary>
    /// <param name="componentRecoveryRegistry">组件恢复注册表。</param>
    public ComponentRecoveryExecutor(IComponentRecoveryRegistry componentRecoveryRegistry)
    {
        _componentRecoveryRegistry = componentRecoveryRegistry ?? throw new ArgumentNullException(nameof(componentRecoveryRegistry));
    }

    /// <summary>
    /// 尝试恢复指定组件。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>组件恢复结果。</returns>
    public async Task<ComponentRecoveryResult?> TryRecoverAsync(string componentName, CancellationToken cancellationToken = default)
    {
        ComponentRecoveryRegistration? registration = _componentRecoveryRegistry.Get(componentName);
        if (registration == null)
        {
            return null;
        }

        string detail = await registration.RecoveryAction(cancellationToken);
        bool verified = registration.VerificationAction == null || await registration.VerificationAction(cancellationToken);
        return new ComponentRecoveryResult(
            registration.ComponentName,
            registration.RecoveryKind,
            registration.ModuleName,
            true,
            verified,
            string.IsNullOrWhiteSpace(detail) ? "recovery executed" : detail);
    }
}
