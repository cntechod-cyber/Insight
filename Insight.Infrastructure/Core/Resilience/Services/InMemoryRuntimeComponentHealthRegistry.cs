using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Infrastructure.Core.Resilience.Models;

namespace Insight.Infrastructure.Core.Resilience.Services;

/// <summary>
/// 基于内存的运行时组件健康注册表。
/// </summary>
public sealed class InMemoryRuntimeComponentHealthRegistry : IRuntimeComponentHealthRegistry
{
    /// <summary>
    /// 并发同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

    /// <summary>
    /// 组件健康状态集合。
    /// </summary>
    private readonly Dictionary<string, RuntimeComponentHealthState> _states = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 上报组件心跳。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <param name="componentType">组件类型。</param>
    /// <param name="observedAtUtc">观测时间。</param>
    /// <param name="detail">附加明细。</param>
    public void ReportHeartbeat(string componentName, RuntimeComponentType componentType, DateTime observedAtUtc, string? detail = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentName);

        lock (_syncRoot)
        {
            RuntimeComponentHealthState state = GetOrCreateState(componentName, componentType, observedAtUtc);
            state.ComponentType = componentType;
            state.LastHeartbeatUtc = observedAtUtc;
            state.LastDetail = detail;
            state.ConsecutiveFailures = 0;
            state.State = RuntimeComponentState.Healthy;
        }
    }

    /// <summary>
    /// 上报组件进度。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <param name="componentType">组件类型。</param>
    /// <param name="progressValue">累计进度值。</param>
    /// <param name="observedAtUtc">观测时间。</param>
    /// <param name="backlog">积压量。</param>
    /// <param name="executionLatencyMs">执行耗时毫秒数。</param>
    /// <param name="detail">附加明细。</param>
    public void ReportProgress(string componentName, RuntimeComponentType componentType, long progressValue, DateTime observedAtUtc, int? backlog = null, double? executionLatencyMs = null, string? detail = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentName);

        lock (_syncRoot)
        {
            RuntimeComponentHealthState state = GetOrCreateState(componentName, componentType, observedAtUtc);
            state.ComponentType = componentType;
            state.LastHeartbeatUtc = observedAtUtc;
            if (progressValue > state.ProgressValue)
            {
                state.LastProgressUtc = observedAtUtc;
            }

            state.ProgressValue = Math.Max(progressValue, state.ProgressValue);
            state.ConsecutiveFailures = 0;
            state.Backlog = backlog;
            state.LastExecutionLatencyMs = executionLatencyMs;
            state.LastDetail = detail;
            state.State = RuntimeComponentState.Healthy;
        }
    }

    /// <summary>
    /// 上报组件失败。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <param name="componentType">组件类型。</param>
    /// <param name="observedAtUtc">观测时间。</param>
    /// <param name="detail">失败明细。</param>
    public void ReportFailure(string componentName, RuntimeComponentType componentType, DateTime observedAtUtc, string? detail = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentName);

        lock (_syncRoot)
        {
            RuntimeComponentHealthState state = GetOrCreateState(componentName, componentType, observedAtUtc);
            state.ComponentType = componentType;
            state.LastHeartbeatUtc = observedAtUtc;
            state.LastFailureUtc = observedAtUtc;
            state.ConsecutiveFailures++;
            state.LastDetail = detail;
            state.State = RuntimeComponentState.Degraded;
        }
    }

    /// <summary>
    /// 获取所有组件健康快照。
    /// </summary>
    /// <returns>组件健康快照集合。</returns>
    public IReadOnlyCollection<RuntimeComponentHealthSnapshot> GetSnapshots()
    {
        lock (_syncRoot)
        {
            return _states.Values
                .Select(item => new RuntimeComponentHealthSnapshot(
                    item.ComponentName,
                    item.ComponentType,
                    item.FirstSeenAtUtc,
                    item.LastHeartbeatUtc,
                    item.LastProgressUtc,
                    item.LastFailureUtc,
                    item.ProgressValue,
                    item.ConsecutiveFailures,
                    item.Backlog,
                    item.LastExecutionLatencyMs,
                    item.LastDetail,
                    item.State))
                .ToArray();
        }
    }

    /// <summary>
    /// 更新组件状态。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <param name="state">组件状态。</param>
    public void UpdateState(string componentName, RuntimeComponentState state)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentName);

        lock (_syncRoot)
        {
            if (_states.TryGetValue(componentName, out RuntimeComponentHealthState? healthState))
            {
                healthState.State = state;
            }
        }
    }

    /// <summary>
    /// 获取或创建组件健康状态。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <param name="componentType">组件类型。</param>
    /// <param name="observedAtUtc">观测时间。</param>
    /// <returns>组件健康状态。</returns>
    private RuntimeComponentHealthState GetOrCreateState(string componentName, RuntimeComponentType componentType, DateTime observedAtUtc)
    {
        if (_states.TryGetValue(componentName, out RuntimeComponentHealthState? state))
        {
            return state;
        }

        state = new RuntimeComponentHealthState
        {
            ComponentName = componentName,
            ComponentType = componentType,
            FirstSeenAtUtc = observedAtUtc,
            LastHeartbeatUtc = observedAtUtc
        };
        _states[componentName] = state;
        return state;
    }
}
