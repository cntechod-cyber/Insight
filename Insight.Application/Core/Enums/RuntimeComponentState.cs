namespace Insight.Application.Core.Enums;

/// <summary>
/// 运行时组件健康状态。
/// </summary>
public enum RuntimeComponentState
{
    /// <summary>
    /// 健康。
    /// </summary>
    Healthy = 0,

    /// <summary>
    /// 降级。
    /// </summary>
    Degraded = 1,

    /// <summary>
    /// 停滞。
    /// </summary>
    Stalled = 2
}
