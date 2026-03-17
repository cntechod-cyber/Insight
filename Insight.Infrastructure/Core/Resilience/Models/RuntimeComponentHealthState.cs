using Insight.Application.Core.Enums;

namespace Insight.Infrastructure.Core.Resilience.Models;

/// <summary>
/// 运行时组件健康状态实体。
/// </summary>
internal sealed class RuntimeComponentHealthState
{
    /// <summary>
    /// 组件名称。
    /// </summary>
    public string ComponentName { get; set; } = string.Empty;

    /// <summary>
    /// 组件类型。
    /// </summary>
    public RuntimeComponentType ComponentType { get; set; }

    /// <summary>
    /// 首次观测时间。
    /// </summary>
    public DateTime FirstSeenAtUtc { get; set; }

    /// <summary>
    /// 最后心跳时间。
    /// </summary>
    public DateTime LastHeartbeatUtc { get; set; }

    /// <summary>
    /// 最后进度推进时间。
    /// </summary>
    public DateTime? LastProgressUtc { get; set; }

    /// <summary>
    /// 最后失败时间。
    /// </summary>
    public DateTime? LastFailureUtc { get; set; }

    /// <summary>
    /// 累计进度值。
    /// </summary>
    public long ProgressValue { get; set; }

    /// <summary>
    /// 连续失败次数。
    /// </summary>
    public int ConsecutiveFailures { get; set; }

    /// <summary>
    /// 当前积压量。
    /// </summary>
    public int? Backlog { get; set; }

    /// <summary>
    /// 最近执行耗时毫秒数。
    /// </summary>
    public double? LastExecutionLatencyMs { get; set; }

    /// <summary>
    /// 最近明细。
    /// </summary>
    public string? LastDetail { get; set; }

    /// <summary>
    /// 当前状态。
    /// </summary>
    public RuntimeComponentState State { get; set; } = RuntimeComponentState.Healthy;
}
