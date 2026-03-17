using Insight.Application.Core.Enums;

namespace Insight.Application.Core.Models;

/// <summary>
/// 运行时组件健康快照。
/// </summary>
/// <param name="ComponentName">组件名称。</param>
/// <param name="ComponentType">组件类型。</param>
/// <param name="FirstSeenAtUtc">首次观测时间。</param>
/// <param name="LastHeartbeatUtc">最后心跳时间。</param>
/// <param name="LastProgressUtc">最后进度推进时间。</param>
/// <param name="LastFailureUtc">最后失败时间。</param>
/// <param name="ProgressValue">累计进度值。</param>
/// <param name="ConsecutiveFailures">连续失败次数。</param>
/// <param name="Backlog">当前积压量。</param>
/// <param name="LastExecutionLatencyMs">最近执行耗时。</param>
/// <param name="LastDetail">最近明细。</param>
/// <param name="State">当前状态。</param>
public sealed record RuntimeComponentHealthSnapshot(string ComponentName, RuntimeComponentType ComponentType, DateTime FirstSeenAtUtc, DateTime LastHeartbeatUtc, DateTime? LastProgressUtc, DateTime? LastFailureUtc, long ProgressValue, int ConsecutiveFailures, int? Backlog, double? LastExecutionLatencyMs, string? LastDetail, RuntimeComponentState State);
