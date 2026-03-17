using Insight.Application.Core.Enums;
using Insight.Application.Core.Models;

namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 运行时组件健康注册表接口。
/// </summary>
public interface IRuntimeComponentHealthRegistry
{
    /// <summary>
    /// 上报组件心跳。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <param name="componentType">组件类型。</param>
    /// <param name="observedAtUtc">观测时间。</param>
    /// <param name="detail">附加明细。</param>
    void ReportHeartbeat(string componentName, RuntimeComponentType componentType, DateTime observedAtUtc, string? detail = null);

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
    void ReportProgress(string componentName, RuntimeComponentType componentType, long progressValue, DateTime observedAtUtc, int? backlog = null, double? executionLatencyMs = null, string? detail = null);

    /// <summary>
    /// 上报组件失败。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <param name="componentType">组件类型。</param>
    /// <param name="observedAtUtc">观测时间。</param>
    /// <param name="detail">失败明细。</param>
    void ReportFailure(string componentName, RuntimeComponentType componentType, DateTime observedAtUtc, string? detail = null);

    /// <summary>
    /// 获取所有组件健康快照。
    /// </summary>
    /// <returns>组件健康快照集合。</returns>
    IReadOnlyCollection<RuntimeComponentHealthSnapshot> GetSnapshots();

    /// <summary>
    /// 更新组件当前健康状态。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <param name="state">目标健康状态。</param>
    void UpdateState(string componentName, RuntimeComponentState state);
}
