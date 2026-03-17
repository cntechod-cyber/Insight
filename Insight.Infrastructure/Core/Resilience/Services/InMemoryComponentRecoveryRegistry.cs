using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;

namespace Insight.Infrastructure.Core.Resilience.Services;

/// <summary>
/// 基于内存的组件恢复注册表。
/// </summary>
public sealed class InMemoryComponentRecoveryRegistry : IComponentRecoveryRegistry
{
    /// <summary>
    /// 并发同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

    /// <summary>
    /// 恢复注册信息集合。
    /// </summary>
    private readonly Dictionary<string, ComponentRecoveryRegistration> _registrations = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 注册组件恢复信息。
    /// </summary>
    /// <param name="registration">组件恢复注册信息。</param>
    public void Register(ComponentRecoveryRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(registration);

        lock (_syncRoot)
        {
            _registrations[registration.ComponentName] = registration;
        }
    }

    /// <summary>
    /// 获取组件恢复注册信息。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <returns>组件恢复注册信息。</returns>
    public ComponentRecoveryRegistration? Get(string componentName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentName);

        lock (_syncRoot)
        {
            return _registrations.TryGetValue(componentName, out ComponentRecoveryRegistration? registration)
                ? registration
                : null;
        }
    }
}
